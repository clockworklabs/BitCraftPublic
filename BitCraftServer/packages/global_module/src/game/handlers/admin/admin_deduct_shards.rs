use crate::{
    game::handlers::authentication::has_role,
    messages::{
        authentication::Role,
        components::{unclaimed_shards_state, user_state},
        generic::HubItemType,
        global::{granted_hub_item_state, player_shard_state},
    },
};
use spacetimedb::{log, Identity, ReducerContext};
use std::str::FromStr;

// Used to deduct as many shards as possible from a player's in game balance, without failing.
#[spacetimedb::reducer]
pub fn admin_deduct_shards(ctx: &ReducerContext, identity: String, amount: u32) -> Result<(), String> {
    if !has_role(ctx, &ctx.sender(), Role::Admin) {
        return Err("Unauthorized".into());
    }

    let identity = Identity::from_str(identity.as_str()).map_err(|_| "Identity couldn't be parsed".to_string())?;

    let mut remaining = amount;

    if let Some(user_state) = ctx.db.user_state().identity().find(identity) {
        if let Some(mut player_shard_state) = ctx.db.player_shard_state().entity_id().find(user_state.entity_id) {
            let deducted = remaining.min(player_shard_state.shards);
            player_shard_state.shards -= deducted;
            remaining -= deducted;
            ctx.db.player_shard_state().entity_id().update(player_shard_state);
        }
    }

    // Shards granted while the player was offline sit here until their next sign-in
    if remaining > 0 {
        if let Some(mut unclaimed_shards) = ctx.db.unclaimed_shards_state().identity().find(identity) {
            let deducted = remaining.min(unclaimed_shards.shards);
            unclaimed_shards.shards -= deducted;
            remaining -= deducted;
            ctx.db.unclaimed_shards_state().identity().update(unclaimed_shards);
        }
    }

    if let Some(mut granted) = ctx
        .db
        .granted_hub_item_state()
        .identity_and_item_id()
        .filter((identity, 0))
        .find(|x| x.item_type == HubItemType::HexiteShards)
    {
        granted.balance = granted.balance.saturating_sub(amount);
        ctx.db.granted_hub_item_state().entity_id().update(granted);
    }

    if remaining > 0 {
        log::warn!(
            "Deducted shards for {} exceeded the in-game balance: requested {}, deducted {}",
            identity,
            amount,
            amount - remaining
        );
    } else {
        log::info!("Deducted {} shards for {}", amount, identity);
    }

    Ok(())
}
