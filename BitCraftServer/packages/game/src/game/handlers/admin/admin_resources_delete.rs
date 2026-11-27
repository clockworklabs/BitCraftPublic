use spacetimedb::ReducerContext;

use crate::{
    game::handlers::authentication::has_role,
    messages::{
        authentication::Role,
        components::{location_state, resource_state},
    },
};

#[spacetimedb::reducer]
pub fn admin_resources_delete_very_slow(ctx: &ReducerContext, resource_id: i32) -> Result<(), String> {
    if !has_role(ctx, &ctx.sender(), Role::Admin) {
        return Err("Unauthorized".into());
    }

    for resource in ctx.db.resource_state().resource_id().filter(resource_id) {
        resource.despawn_self(ctx);
    }

    Ok(())
}

#[spacetimedb::reducer]
pub fn admin_resources_delete_in_dimension_very_slow(ctx: &ReducerContext, resource_id: i32, dimension_id: u32) -> Result<(), String> {
    if !has_role(ctx, &ctx.sender(), Role::Admin) {
        return Err("Unauthorized".into());
    }

    for resource in ctx.db.resource_state().resource_id().filter(resource_id) {
        if ctx
            .db
            .location_state()
            .entity_id()
            .find(resource.entity_id)
            .is_some_and(|location| location.dimension == dimension_id)
        {
            resource.despawn_self(ctx);
        }
    }

    Ok(())
}
