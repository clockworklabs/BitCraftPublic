use crate::{
    building_desc, building_state,
    game::{
        discovery::Discovery,
        game_state::{self, game_state_filters},
        permission_helper,
    },
    infrastructure_fuel_state, inventory_state,
    messages::{
        components::{ClaimPermission, HealthState, InfrastructureFuelState, InventoryState, Permission, PermissionState},
        game_util::ItemType,
        static_data::{BuildingCategory, BuildingDesc},
    },
    parameters_desc, unwrap_or_err,
};
use spacetimedb::{ReducerContext, Table};

pub fn remaining(fuel: f32, drain: f32, elapsed_ms: u64, max: f32) -> f32 {
    (fuel - drain.max(0.0) * (elapsed_ms as f64 / 3_600_000.0) as f32).clamp(0.0, max.max(0.0))
}

fn quantity_to_fill(current: f32, max: f32, per_item: f32, available: i32) -> i32 {
    if per_item <= 0.0 || !per_item.is_finite() || current >= max {
        return 0;
    }
    available.min(((max - current) / per_item).ceil() as i32).max(0)
}

fn quantity_for_request(current: f32, max: f32, per_item: f32, available: i32, automatic: bool) -> i32 {
    quantity_to_fill(current, max, per_item, if automatic { available.min(1) } else { available })
}

fn current(ctx: &ReducerContext, state: &InfrastructureFuelState, desc: &BuildingDesc) -> f32 {
    remaining(
        state.fuel,
        desc.infrastructure_fuel_drain_per_hour,
        game_state::unix_ms(ctx.timestamp).saturating_sub(game_state::unix_ms(state.updated_at)),
        desc.infrastructure_max_fuel,
    )
}

pub fn is_active(ctx: &ReducerContext, id: u64, desc: &BuildingDesc) -> bool {
    ctx.db
        .infrastructure_fuel_state()
        .entity_id()
        .find(id)
        .is_some_and(|state| current(ctx, &state, desc) > 0.0)
}

// Drain on the same periodic maintenance tick as claims. Effective fuel is also
// calculated when applying effects/refueling, so exhaustion never waits for a tick.
pub fn drain_all(ctx: &ReducerContext) {
    for mut state in ctx.db.infrastructure_fuel_state().iter() {
        let Some(building) = ctx.db.building_state().entity_id().find(state.entity_id) else {
            crate::agents::infrastructure::remove_building(ctx, state.entity_id);
            ctx.db.infrastructure_fuel_state().entity_id().delete(state.entity_id);
            continue;
        };
        let Some(desc) = ctx.db.building_desc().id().find(building.building_description_id) else {
            continue;
        };
        if state.fuel > 0.0 {
            state.fuel = current(ctx, &state, &desc);
            if state.fuel == 0.0 {
                crate::agents::infrastructure::remove_building(ctx, state.entity_id);
            }
            state.updated_at = ctx.timestamp;
            ctx.db.infrastructure_fuel_state().entity_id().update(state);
        }
    }
}

/// source_inventory_id=0 adds one item, selecting inventory first, then nearby owned deployables.
/// Otherwise only the dragged pocket is consumed. All writes are one transaction.
#[spacetimedb::reducer]
pub fn infrastructure_refuel(
    ctx: &ReducerContext,
    building_entity_id: u64,
    source_inventory_id: u64,
    pocket_index: i32,
) -> Result<(), String> {
    let actor = game_state::actor_id(ctx, true)?;
    HealthState::check_incapacitated(ctx, actor, true)?;
    let building = unwrap_or_err!(ctx.db.building_state().entity_id().find(building_entity_id), "Unknown building");
    let desc = unwrap_or_err!(
        ctx.db.building_desc().id().find(building.building_description_id),
        "Unknown building type"
    );
    if !desc.has_category(ctx, BuildingCategory::Infrastructure) {
        return Err("Not an infrastructure building".into());
    }
    if !PermissionState::can_interact_with_building(ctx, actor, &building, Permission::Usage)
        || !permission_helper::can_interact_with_building(ctx, &building, actor, ClaimPermission::Usage)
    {
        return Err("You don't have permission to fuel this building".into());
    }
    let player_coords = game_state_filters::coordinates_any(ctx, actor);
    if building.distance_to(ctx, &player_coords) > 3 {
        return Err("Too far".into());
    }
    if !desc.infrastructure_max_fuel.is_finite() || desc.infrastructure_max_fuel <= 0.0 {
        return Err("Invalid fuel capacity".into());
    }
    let mut state = ctx
        .db
        .infrastructure_fuel_state()
        .entity_id()
        .find(building_entity_id)
        .unwrap_or(InfrastructureFuelState {
            entity_id: building_entity_id,
            fuel: 0.0,
            updated_at: ctx.timestamp,
        });
    state.fuel = current(ctx, &state, &desc);
    let was_active = state.fuel > 0.0;
    state.updated_at = ctx.timestamp;
    if state.fuel >= desc.infrastructure_max_fuel {
        return Err("Fuel is already full".into());
    }
    let mut fuels = desc.infrastructure_fuels.clone().unwrap_or_default();
    fuels.retain(|f| f.fuel.is_finite() && f.fuel > 0.0);
    fuels.sort_by(|a, b| b.fuel.total_cmp(&a.fuel).then(a.item_id.cmp(&b.item_id)));
    let mut inventories = vec![unwrap_or_err!(
        InventoryState::get_player_inventory(ctx, actor),
        "Missing player inventory"
    )];
    let range = ctx.db.parameters_desc().version().find(0).unwrap().withdraw_from_deployables_range;
    inventories.extend(InventoryState::get_nearby_deployable_inventories(
        ctx,
        actor,
        |tile| tile.distance_to(player_coords),
        range,
    ));
    if source_inventory_id != 0 && !inventories.iter().any(|i| i.entity_id == source_inventory_id) {
        return Err("Inventory is not accessible".into());
    }
    let mut consumed = false;
    let automatic = source_inventory_id == 0;
    let mut discovery = Discovery::new(actor);
    for mut inventory in inventories {
        if (automatic && consumed) || state.fuel >= desc.infrastructure_max_fuel {
            break;
        }
        if source_inventory_id != 0 && inventory.entity_id != source_inventory_id {
            continue;
        }
        let mut inventory_changed = false;
        for fuel in &fuels {
            if automatic && consumed { break; }
            for index in 0..inventory.pockets.len() {
                if source_inventory_id != 0 && (pocket_index < 0 || index != pocket_index as usize) {
                    continue;
                }
                if (automatic && consumed) || state.fuel >= desc.infrastructure_max_fuel {
                    break;
                }
                let Some(stack) = inventory.get_at(index) else {
                    continue;
                };
                if stack.item_type != ItemType::Item || stack.item_id != fuel.item_id {
                    continue;
                }
                // Like claim filling, consume whole items and discard capacity overflow.
                let quantity = quantity_for_request(state.fuel, desc.infrastructure_max_fuel, fuel.fuel, stack.quantity, automatic);
                if quantity <= 0 {
                    continue;
                }
                inventory.remove_quantity_at(index, quantity).ok_or("Fuel stack changed")?;
                for output in &fuel.outputs {
                    if output.item_type != ItemType::Item || output.quantity <= 0 {
                        return Err("Invalid fuel output".into());
                    }
                    let mut output = *output;
                    output.quantity = output.quantity.checked_mul(quantity).ok_or("Too many output items")?;
                    if !inventory.add(ctx, output) {
                        return Err("Not enough room for fuel outputs in the source inventory".into());
                    }
                    discovery.acquire_item_stack(ctx, &output);
                }
                state.fuel = (state.fuel + quantity as f32 * fuel.fuel).min(desc.infrastructure_max_fuel);
                consumed = true;
                inventory_changed = true;
            }
        }
        if inventory_changed {
            ctx.db.inventory_state().entity_id().update(inventory);
        }
    }
    if !consumed {
        return Err("No acceptable fuel available".into());
    }
    if ctx.db.infrastructure_fuel_state().entity_id().find(building_entity_id).is_some() {
        ctx.db.infrastructure_fuel_state().entity_id().update(state);
    } else {
        ctx.db.infrastructure_fuel_state().insert(state);
    }
    if !was_active {
        crate::agents::infrastructure::became_active(ctx, building_entity_id);
    }
    discovery.commit(ctx);
    Ok(())
}
