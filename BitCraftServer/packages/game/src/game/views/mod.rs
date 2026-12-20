use std::collections::BTreeSet;

use spacetimedb::{view, AnonymousViewContext, SpacetimeType, ViewContext};

use crate::game::world_gen::resources_log::resources_log__view;
use crate::messages::components::{
    crumb_trail_exposed_state__view, player_username_state__view, prospecting_state__view, user_state__view, CrumbTrailExposedState,
    ProspectingParticipant,
};
use crate::messages::static_data::{resource_clump_desc__view, resource_desc__view};

#[view(accessor = prospecting_participants, name = "prospecting_participants", public)]
pub fn prospecting_participants(ctx: &ViewContext) -> Vec<ProspectingParticipant> {
    let mut participants = Vec::new();

    let actor_id = match ctx.db.user_state().identity().find(ctx.sender()) {
        Some(user) => user.entity_id,
        None => return participants,
    };

    if let Some(my_prospecting) = ctx.db.prospecting_state().entity_id().find(actor_id) {
        for participant in ctx
            .db
            .prospecting_state()
            .crumb_trail_entity_id()
            .filter(my_prospecting.crumb_trail_entity_id)
        {
            participants.push(ProspectingParticipant {
                player_name: ctx
                    .db
                    .player_username_state()
                    .entity_id()
                    .find(participant.entity_id)
                    .unwrap()
                    .username
                    .clone(),
                node: participant.ongoing_step,
            });
        }
    }

    participants
}

#[view(accessor = exposed_breadcrumbs, name = "exposed_breadcrumbs", public)]
pub fn exposed_breadcrumbs(ctx: &ViewContext) -> Vec<CrumbTrailExposedState> {
    let actor_id = match ctx.db.user_state().identity().find(ctx.sender()) {
        Some(user) => user.entity_id,
        None => return Vec::new(),
    };

    if let Some(my_prospecting) = ctx.db.prospecting_state().entity_id().find(actor_id) {
        let exposed_trail = ctx
            .db
            .crumb_trail_exposed_state()
            .crumb_trail_entity_id()
            .find(my_prospecting.crumb_trail_entity_id)
            .unwrap();
        return vec![exposed_trail];
    }
    Vec::new()
}

#[derive(SpacetimeType)]
pub struct CompendiumResourceBiome {
    pub resource_id: i32,
    pub biome: u8,
}

#[view(accessor = compendium_resource_biomes, public)]
pub fn compendium_resource_biomes(ctx: &AnonymousViewContext) -> Vec<CompendiumResourceBiome> {
    let Some(log) = ctx.db.resources_log().version().find(0) else {
        return Vec::new();
    };

    let mut pairs = BTreeSet::new();
    for entry in log.resource_clumps {
        if let Some(clump) = ctx.db.resource_clump_desc().id().find(entry.clump_id) {
            let visible_resources: Vec<_> = clump
                .resource_id
                .into_iter()
                .filter(|id| {
                    ctx.db
                        .resource_desc()
                        .id()
                        .find(id)
                        .is_some_and(|resource| resource.compendium_entry)
                })
                .collect();
            for spawn in entry.spawn_info.into_iter().filter(|spawn| spawn.chance > 0.0) {
                if let Ok(biome) = u8::try_from(spawn.biome_index) {
                    pairs.extend(visible_resources.iter().copied().map(|id| (id, biome)));
                }
            }
        }
    }

    pairs
        .into_iter()
        .map(|(resource_id, biome)| CompendiumResourceBiome { resource_id, biome })
        .collect()
}
