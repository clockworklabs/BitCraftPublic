use crate::{
    agents, building_desc, building_state,
    game::{coordinates::SmallHexTile, handlers::buildings::infrastructure_refuel::is_active},
    location_state,
    messages::{
        authentication::ServerIdentity,
        components::{LocationState, PlaceableState},
        static_data::BuildingCategory,
    },
    placeable_desc, placeable_interaction_desc, placeable_state,
};
use spacetimedb::{log, ReducerContext, Table, Timestamp};
use std::{collections::BTreeSet, time::Duration};

pub const BATCH_SECONDS: u64 = 5;
pub const MAX_TARGETS: usize = 1024;
pub const MAX_SCAN_TILES: usize = 8192;
const MAX_SCAN_BUILDINGS: usize = 64;

// Derived tables are private: coverage and queue bookkeeping produce no player
// subscription updates. They are rebuilt after relevant static-data imports.
#[spacetimedb::table(accessor = infrastructure_index_state)]
pub struct InfrastructureIndexState {
    #[primary_key]
    pub id: u8,
    pub dirty: bool,
}

#[spacetimedb::table(accessor = infrastructure_coverage,
    index(accessor = chunk_index, btree(columns = [chunk_index])),
    index(accessor = building_entity_id, btree(columns = [building_entity_id])))]
pub struct InfrastructureCoverage {
    #[primary_key]
    #[auto_inc]
    pub id: u64,
    pub chunk_index: u64,
    pub building_entity_id: u64,
}

#[spacetimedb::table(accessor = infrastructure_rule,
    index(accessor = placeable_id, btree(columns = [placeable_id])))]
pub struct InfrastructureRule {
    #[primary_key]
    pub id: u64,
    pub placeable_id: i32,
    pub interaction_id: i32,
}

#[spacetimedb::table(accessor = infrastructure_pending,
    index(accessor = queued_at, btree(columns = [queued_at])))]
#[derive(Clone)]
pub struct InfrastructurePending {
    #[primary_key]
    pub entity_id: u64,
    pub placeable_id: i32,
    pub x: i32,
    pub z: i32,
    pub dimension: u32,
    pub queued_at: Timestamp,
}

#[spacetimedb::table(accessor = infrastructure_scan_job, index(accessor = queued_at, btree(columns = [queued_at])))]
pub struct InfrastructureScanJob {
    #[primary_key]
    pub entity_id: u64,
    pub indexed: bool,
    pub next_tile: u32,
    pub queued_at: Timestamp,
}

#[spacetimedb::table(accessor = infrastructure_batch_timer, scheduled(infrastructure_batch, at = scheduled_at))]
pub struct InfrastructureBatchTimer {
    #[primary_key]
    pub scheduled_id: u64,
    pub scheduled_at: spacetimedb::ScheduleAt,
}

/// Private profiling counters. Reducer timing is available in server metrics.
#[spacetimedb::table(accessor = infrastructure_batch_metrics)]
pub struct InfrastructureBatchMetrics {
    #[primary_key]
    pub id: u8,
    pub timestamp: Timestamp,
    pub scanned_tiles: u32,
    pub processed: u32,
    pub transformed: u32,
    pub stale: u32,
    pub invalid_outcomes: u32,
    pub pending: u64,
    pub scan_jobs: u64,
    pub maximum_wait_ms: u64,
}

fn rule_key(building_id: i32, placeable_id: i32) -> u64 {
    ((building_id as u32 as u64) << 32) | placeable_id as u32 as u64
}

/// Bootstrap already-running regions after publish. Once initialized this
/// requires one primary-key lookup, with no radius scans or state writes.
pub fn ensure_initialized(ctx: &ReducerContext) {
    if ctx.db.infrastructure_index_state().id().find(0).is_some() {
        return;
    }
    ctx.db
        .infrastructure_index_state()
        .insert(InfrastructureIndexState { id: 0, dirty: true });
    ctx.db.infrastructure_batch_timer().insert(InfrastructureBatchTimer {
        scheduled_id: 1,
        scheduled_at: Duration::from_secs(BATCH_SECONDS).into(),
    });
}

pub fn invalidate(ctx: &ReducerContext) {
    ensure_initialized(ctx);
    ctx.db
        .infrastructure_index_state()
        .id()
        .update(InfrastructureIndexState { id: 0, dirty: true });
}

pub fn remove_building(ctx: &ReducerContext, id: u64) {
    ctx.db.infrastructure_coverage().building_entity_id().delete(id);
    ctx.db.infrastructure_scan_job().entity_id().delete(id);
}

pub fn building_changed(ctx: &ReducerContext, id: u64) {
    ensure_initialized(ctx);
    remove_building(ctx, id);
    if let Some(building) = ctx.db.building_state().entity_id().find(id) {
        if let Some(desc) = ctx.db.building_desc().id().find(building.building_description_id) {
            if desc.infrastructure_radius > 0 && desc.has_category(ctx, BuildingCategory::Infrastructure) && is_active(ctx, id, &desc) {
                ctx.db.infrastructure_scan_job().insert(InfrastructureScanJob {
                    entity_id: id,
                    indexed: false,
                    next_tile: 0,
                    queued_at: ctx.timestamp,
                });
            }
        }
    }
}

/// Refueling already-active infrastructure does not need another area scan.
pub fn became_active(ctx: &ReducerContext, id: u64) {
    ensure_initialized(ctx);
    let job = InfrastructureScanJob {
        entity_id: id,
        indexed: false,
        next_tile: 0,
        queued_at: ctx.timestamp,
    };
    // A partial scan can still exist when fuel expires and is replenished between
    // batches. Restart it to catch crops planted in its already-scanned area.
    if ctx.db.infrastructure_scan_job().entity_id().find(id).is_some() {
        ctx.db.infrastructure_scan_job().entity_id().update(job);
    } else {
        ctx.db.infrastructure_scan_job().insert(job);
    }
}

fn rebuild(ctx: &ReducerContext) {
    ctx.db.infrastructure_coverage().clear();
    ctx.db.infrastructure_rule().clear();
    ctx.db.infrastructure_scan_job().clear();
    ctx.db.infrastructure_pending().clear();
    for desc in ctx.db.building_desc().iter() {
        if desc.infrastructure_radius <= 0 || !desc.has_category(ctx, BuildingCategory::Infrastructure) {
            continue;
        }
        let mut ids = desc.infrastructure_placeable_interaction_ids.clone().unwrap_or_default();
        ids.sort_unstable();
        for id in ids {
            if let Some(interaction) = ctx.db.placeable_interaction_desc().id().find(id) {
                let key = rule_key(desc.id, interaction.placeable_id);
                if ctx.db.infrastructure_rule().id().find(key).is_none() {
                    ctx.db.infrastructure_rule().insert(InfrastructureRule {
                        id: key,
                        placeable_id: interaction.placeable_id,
                        interaction_id: id,
                    });
                }
            }
        }
        // Existing buildings are enqueued here; their coverage and area scans
        // are built in bounded batches instead of walking every radius at once.
        for building in ctx.db.building_state().building_description_id().filter(desc.id) {
            // Empty infrastructure is registered on activation, avoiding a large
            // backlog of useless scan jobs when an existing region is rebuilt.
            if !is_active(ctx, building.entity_id, &desc) {
                continue;
            }
            ctx.db.infrastructure_scan_job().insert(InfrastructureScanJob {
                entity_id: building.entity_id,
                indexed: false,
                next_tile: 0,
                queued_at: ctx.timestamp,
            });
        }
    }
    ctx.db
        .infrastructure_index_state()
        .id()
        .update(InfrastructureIndexState { id: 0, dirty: false });
}

fn eligible(ctx: &ReducerContext, placeable_id: i32) -> bool {
    ctx.db.infrastructure_rule().placeable_id().filter(placeable_id).next().is_some()
}

fn matching_interaction(ctx: &ReducerContext, building_id: u64, placeable_id: i32, tile: SmallHexTile) -> Option<i32> {
    let building = ctx.db.building_state().entity_id().find(building_id)?;
    let desc = ctx.db.building_desc().id().find(building.building_description_id)?;
    let center = ctx.db.location_state().entity_id().find(building_id)?.coordinates();
    if desc.infrastructure_radius <= 0
        || center.distance_to(tile) > desc.infrastructure_radius
        || !desc.has_category(ctx, BuildingCategory::Infrastructure)
        || !is_active(ctx, building_id, &desc)
    {
        return None;
    }
    let rule = ctx.db.infrastructure_rule().id().find(rule_key(desc.id, placeable_id))?;
    // Protect against imports that invalidate the index before its next rebuild.
    desc.infrastructure_placeable_interaction_ids
        .as_ref()?
        .contains(&rule.interaction_id)
        .then_some(rule.interaction_id)
}

fn covered_interaction(ctx: &ReducerContext, placeable_id: i32, tile: SmallHexTile) -> Option<i32> {
    ctx.db
        .infrastructure_coverage()
        .chunk_index()
        .filter(tile.chunk_coordinates().chunk_index())
        .filter_map(|entry| matching_interaction(ctx, entry.building_entity_id, placeable_id, tile))
        .min()
}

fn enqueue(ctx: &ReducerContext, entity_id: u64, placeable_id: i32, tile: SmallHexTile) {
    if ctx.db.infrastructure_pending().entity_id().find(entity_id).is_none() {
        ctx.db.infrastructure_pending().insert(InfrastructurePending {
            entity_id,
            placeable_id,
            x: tile.x,
            z: tile.z,
            dimension: tile.dimension,
            queued_at: ctx.timestamp,
        });
    }
}

pub fn placeable_spawned(ctx: &ReducerContext, entity_id: u64, placeable_id: i32, tile: SmallHexTile) {
    if eligible(ctx, placeable_id) && covered_interaction(ctx, placeable_id, tile).is_some() {
        enqueue(ctx, entity_id, placeable_id, tile);
    }
}

pub fn placeable_removed(ctx: &ReducerContext, entity_id: u64) {
    ctx.db.infrastructure_pending().entity_id().delete(entity_id);
}

fn scan_buildings(ctx: &ReducerContext) -> usize {
    let jobs: Vec<_> = ctx
        .db
        .infrastructure_scan_job()
        .queued_at()
        .filter(..=ctx.timestamp)
        .take(MAX_SCAN_BUILDINGS)
        .collect();
    let mut visited = 0;
    for mut job in jobs {
        if visited >= MAX_SCAN_TILES {
            break;
        }
        let Some(building) = ctx.db.building_state().entity_id().find(job.entity_id) else {
            remove_building(ctx, job.entity_id);
            continue;
        };
        let Some(desc) = ctx.db.building_desc().id().find(building.building_description_id) else {
            remove_building(ctx, job.entity_id);
            continue;
        };
        let Some(location) = ctx.db.location_state().entity_id().find(job.entity_id) else {
            remove_building(ctx, job.entity_id);
            continue;
        };
        if desc.infrastructure_radius <= 0 || !desc.has_category(ctx, BuildingCategory::Infrastructure) {
            remove_building(ctx, job.entity_id);
            continue;
        }
        // Empty buildings need no area/index scan. Activation queues a fresh
        // backfill, covering crops planted while this building had no fuel.
        if !is_active(ctx, job.entity_id, &desc) {
            ctx.db.infrastructure_scan_job().entity_id().delete(job.entity_id);
            continue;
        }
        if !job.indexed {
            ctx.db.infrastructure_coverage().building_entity_id().delete(job.entity_id);
            job.indexed = true;
        }
        let mut chunks: BTreeSet<_> = ctx
            .db
            .infrastructure_coverage()
            .building_entity_id()
            .filter(job.entity_id)
            .map(|row| row.chunk_index)
            .collect();
        let mut tiles = SmallHexTile::coordinates_in_radius_with_center_iter(location.coordinates(), desc.infrastructure_radius)
            .skip(job.next_tile as usize)
            .peekable();
        while visited < MAX_SCAN_TILES {
            let Some(tile) = tiles.next() else {
                break;
            };
            visited += 1;
            job.next_tile += 1;
            let chunk_index = tile.chunk_coordinates().chunk_index();
            if chunks.insert(chunk_index) {
                ctx.db.infrastructure_coverage().insert(InfrastructureCoverage {
                    id: 0,
                    chunk_index,
                    building_entity_id: job.entity_id,
                });
            }
            for location in LocationState::select_all(ctx, &tile) {
                if let Some(placeable) = ctx.db.placeable_state().entity_id().find(location.entity_id) {
                    if ctx
                        .db
                        .infrastructure_rule()
                        .id()
                        .find(rule_key(desc.id, placeable.placeable_id))
                        .is_some()
                    {
                        enqueue(ctx, placeable.entity_id, placeable.placeable_id, tile);
                    }
                }
            }
        }
        if tiles.peek().is_none() {
            ctx.db.infrastructure_scan_job().entity_id().delete(job.entity_id);
        } else {
            ctx.db.infrastructure_scan_job().entity_id().update(job);
        }
    }
    visited
}

#[spacetimedb::reducer]
#[bitcraft_macro::shared_table_reducer]
fn infrastructure_batch(ctx: &ReducerContext, _timer: InfrastructureBatchTimer) -> Result<(), String> {
    ServerIdentity::validate_server_or_admin(ctx)?;
    if !agents::should_run(ctx) {
        return Ok(());
    }
    if ctx.db.infrastructure_index_state().id().find(0).is_some_and(|state| state.dirty) {
        rebuild(ctx);
    }
    let scanned_tiles = scan_buildings(ctx);
    // Process oldest targets first and snapshot before transforming: replacement
    // stages are queued for the next transaction, never recursively advanced.
    let targets: Vec<_> = ctx
        .db
        .infrastructure_pending()
        .queued_at()
        .filter(..=ctx.timestamp)
        .take(MAX_TARGETS)
        .collect();
    if targets.is_empty() && scanned_tiles == 0 {
        return Ok(());
    }
    let mut metrics = InfrastructureBatchMetrics {
        id: 0,
        timestamp: ctx.timestamp,
        scanned_tiles: scanned_tiles as u32,
        processed: targets.len() as u32,
        transformed: 0,
        stale: 0,
        invalid_outcomes: 0,
        pending: 0,
        scan_jobs: 0,
        maximum_wait_ms: 0,
    };
    for target in targets {
        metrics.maximum_wait_ms = metrics
            .maximum_wait_ms
            .max(crate::game::game_state::unix_ms(ctx.timestamp).saturating_sub(crate::game::game_state::unix_ms(target.queued_at)));
        ctx.db.infrastructure_pending().entity_id().delete(target.entity_id);
        let tile = SmallHexTile {
            x: target.x,
            z: target.z,
            dimension: target.dimension,
        };
        let Some(placeable) = ctx.db.placeable_state().entity_id().find(target.entity_id) else {
            metrics.stale += 1;
            continue;
        };
        if placeable.placeable_id != target.placeable_id
            || ctx
                .db
                .location_state()
                .entity_id()
                .find(target.entity_id)
                .is_none_or(|l| l.coordinates() != tile)
        {
            metrics.stale += 1;
            continue;
        }
        let Some(interaction_id) = covered_interaction(ctx, placeable.placeable_id, tile) else {
            metrics.stale += 1;
            continue;
        };
        let Some(interaction) = ctx.db.placeable_interaction_desc().id().find(interaction_id) else {
            metrics.stale += 1;
            continue;
        };
        let outcome = PlaceableState::pick_growth_outcome(ctx, interaction.on_destroy_outcomes);
        if outcome
            .as_ref()
            .is_some_and(|o| o.placeable_id != 0 && ctx.db.placeable_desc().id().find(o.placeable_id).is_none())
        {
            metrics.invalid_outcomes += 1;
            log::warn!(
                "Infrastructure interaction {interaction_id} has an invalid replacement; leaving target {} intact",
                target.entity_id
            );
            continue;
        }
        placeable.despawn(ctx);
        if let Some(outcome) = outcome {
            PlaceableState::spawn_growth_outcome_with_fallback(ctx, placeable.owner_entity_id, tile, placeable.direction_index, &outcome)?;
        }
        metrics.transformed += 1;
    }
    metrics.pending = ctx.db.infrastructure_pending().count();
    metrics.scan_jobs = ctx.db.infrastructure_scan_job().count();
    if ctx.db.infrastructure_batch_metrics().id().find(0).is_some() {
        ctx.db.infrastructure_batch_metrics().id().update(metrics);
    } else {
        ctx.db.infrastructure_batch_metrics().insert(metrics);
    }
    Ok(())
}
