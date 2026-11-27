use spacetimedb::{log, ReducerContext, Table};

use crate::{
    game::handlers::authentication::has_role,
    messages::{
        authentication::Role,
        generic::{resource_count, ResourceCount},
    },
    resource_state,
};

#[spacetimedb::reducer]
pub fn admin_recount_resources(ctx: &ReducerContext, resource_description_id: i32) -> Result<(), String> {
    if !has_role(ctx, &ctx.sender(), Role::Admin) {
        return Err("Unauthorized".into());
    }

    let resource_id = resource_description_id;
    let num_in_world = i32::try_from(ctx.db.resource_state().resource_id().filter(resource_id).count())
        .map_err(|_| format!("Resource count exceeds i32::MAX for resource_id: {}", resource_id))?;

    if let Some(mut count) = ctx.db.resource_count().resource_id().find(resource_id) {
        log::info!("Recount resource {}: {} -> {}", resource_id, count.num_in_world, num_in_world);
        if count.num_in_world != num_in_world {
            count.num_in_world = num_in_world;
            ctx.db.resource_count().resource_id().update(count);
        }
    } else {
        log::info!("Recount resource {}: missing -> {}", resource_id, num_in_world);
        ctx.db.resource_count().insert(ResourceCount { resource_id, num_in_world });
    }
    Ok(())
}
