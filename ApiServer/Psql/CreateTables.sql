create extension if not exists pgcrypto;

create schema if not exists bitcraft_beta;

create table if not exists bitcraft_beta.email_access_code
(
    email       text not null
        primary key,
    access_code text not null
);

create table if not exists bitcraft_beta.account_identifiers
(
    hub_account_id integer not null
        constraint account_identifiers_pk
            primary key,
    identity       text    not null,
    auth_token     bytea   not null,
    steam_id       bigint
);

create table if not exists bitcraft_beta.steam_microtransactions
(
    order_id       bigserial
        primary key,
    steam_id       bigint      not null,
    item_id        integer     not null,
    transaction_id bigint,
    status         varchar(20) not null
        constraint steam_microtransactions_status_check
            check ((status)::text = ANY
                   (ARRAY [('Pending'::character varying)::text, ('Initialized'::character varying)::text, ('Cancelled'::character varying)::text, ('Authorized'::character varying)::text, ('Finalized'::character varying)::text, ('InitializeError'::character varying)::text, ('FinalizeError'::character varying)::text])),
    created_at     timestamp with time zone default CURRENT_TIMESTAMP,
    updated_at     timestamp with time zone default CURRENT_TIMESTAMP
);

create table if not exists bitcraft_beta.client_disconnect_reports
(
    id                          bigserial
        primary key,
    received_at                 timestamp with time zone not null default CURRENT_TIMESTAMP,
    occurred_at                 timestamp with time zone not null,
    identity                    text,
    ip                          inet,
    error                       text                     not null,
    error_detail                text,
    close_code                  integer,
    native_error_code           integer,
    hresult                     integer,
    module_name                 text,
    platform                    text,
    build_number                integer,
    connection_duration_seconds double precision,
    internet_reachability       text,
    reported_after_reconnect    boolean                  not null default false
);

create index if not exists client_disconnect_reports_received_at_idx
    on bitcraft_beta.client_disconnect_reports (received_at);

create table if not exists bitcraft_beta.deleted_account_identifiers
(
    hub_account_id integer not null
        constraint account_identifiers_pk
            primary key,
    identity       text    not null,
    auth_token     bytea   not null,
    steam_id       bigint
);
