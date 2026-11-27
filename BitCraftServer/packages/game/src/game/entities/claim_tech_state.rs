
use spacetimedb::ReducerContext;

use crate::{claim_tech_desc, messages::components::ClaimTechState};

fn highest_destroy_multiplier(multipliers: impl IntoIterator<Item = f32>) -> f32 {
    multipliers.into_iter().filter(|value| value.is_finite()).fold(1.0, f32::max)
}

impl ClaimTechState {
    pub fn destroy_multiplier(&self, ctx: &ReducerContext) -> f32 {
        highest_destroy_multiplier(
            self.learned
                .iter()
                .filter_map(|id| ctx.db.claim_tech_desc().id().find(id).map(|desc| desc.destroy_multiplier)),
        )
    }

    pub fn max_supplies(&self, ctx: &ReducerContext) -> f32 {
        self.learned
            .iter()
            .map(|id| ctx.db.claim_tech_desc().id().find(id).unwrap().supplies)
            .max()
            .unwrap() as f32
    }

    pub fn max_members(&self, ctx: &ReducerContext) -> i32 {
        self.learned
            .iter()
            .map(|id| ctx.db.claim_tech_desc().id().find(id).unwrap().members)
            .max()
            .unwrap()
    }

    pub fn max_tiles(&self, ctx: &ReducerContext) -> i32 {
        self.learned
            .iter()
            .map(|id| ctx.db.claim_tech_desc().id().find(id).unwrap().area)
            .max()
            .unwrap()
    }

    pub fn max_tier(&self, ctx: &ReducerContext) -> i32 {
        self.learned
            .iter()
            .filter_map(|id| ctx.db.claim_tech_desc().id().find(id).map(|desc| desc.tier))
            .max()
            .unwrap_or(0)
    }

    pub fn min_xp_to_mint_hex_coin(&self, ctx: &ReducerContext) -> u32 {
        self
            .learned
            .iter()
            .map(|id| {
                if let Some(claim_tech_desc) = ctx.db.claim_tech_desc().id().find(id) {
                    if claim_tech_desc.xp_to_mint_hex_coin > 0 {
                        return claim_tech_desc.xp_to_mint_hex_coin;
                    }
                }
                u32::MAX
            })
            .min()
            .unwrap()
    }

    pub fn has_unlocked_tech(&self, tech_id: i32) -> bool {
        self.learned.contains(&tech_id)
    }
}

#[cfg(test)]
mod destroy_multiplier_tests {
    use super::highest_destroy_multiplier;

    #[test]
    fn no_upgrades_use_default() {
        assert_eq!(highest_destroy_multiplier([]), 1.0);
        assert_eq!(highest_destroy_multiplier([1.0, 1.0]), 1.0);
    }

    #[test]
    fn shared_helper_does_not_override_settlement_upgrade() {
        assert_eq!(highest_destroy_multiplier([1.25, 2.0, 2.75, 1.0]), 2.75);
        assert_eq!(highest_destroy_multiplier([1.0, 2.75, 2.0, 1.25]), 2.75);
    }

    #[test]
    fn upgrades_do_not_stack() {
        assert_eq!(highest_destroy_multiplier([1.25, 2.0, 2.75, 3.5, 4.25, 5.0, 5.75, 6.5, 7.25]), 7.25);
    }

    #[test]
    fn invalid_values_cannot_break_damage() {
        assert_eq!(highest_destroy_multiplier([f32::NAN, f32::INFINITY, -1.0, 0.0, 1.25]), 1.25);
    }
}
