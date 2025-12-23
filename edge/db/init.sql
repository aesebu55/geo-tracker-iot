-- ===========================================
-- Geo Tracker IoT - Database Initialization
-- ===========================================

-- Enable TimescaleDB extension
CREATE EXTENSION IF NOT EXISTS timescaledb;

-- ===========================================
-- Sensor Readings (time-series data)
-- ===========================================
CREATE TABLE IF NOT EXISTS sensor_readings (
    time        TIMESTAMPTZ NOT NULL,
    node_id     VARCHAR(20) NOT NULL,
    node_type   VARCHAR(20) NOT NULL,
    sensor_name VARCHAR(50) NOT NULL,
    value       DOUBLE PRECISION NOT NULL,
    unit        VARCHAR(10),
    context     VARCHAR(10) DEFAULT 'vehicle'  -- 'vehicle' or 'home'
);

-- Convert to hypertable for time-series optimization
SELECT create_hypertable('sensor_readings', 'time', if_not_exists => TRUE);

-- Index for common queries
CREATE INDEX IF NOT EXISTS idx_readings_node ON sensor_readings (node_id, time DESC);
CREATE INDEX IF NOT EXISTS idx_readings_type ON sensor_readings (node_type, time DESC);
CREATE INDEX IF NOT EXISTS idx_readings_context ON sensor_readings (context, time DESC);

-- ===========================================
-- GPS Tracks (position history)
-- ===========================================
CREATE TABLE IF NOT EXISTS gps_tracks (
    time        TIMESTAMPTZ NOT NULL,
    latitude    DOUBLE PRECISION NOT NULL,
    longitude   DOUBLE PRECISION NOT NULL,
    altitude    DOUBLE PRECISION,
    speed       DOUBLE PRECISION,
    heading     DOUBLE PRECISION,
    satellites  INTEGER,
    hdop        DOUBLE PRECISION
);

SELECT create_hypertable('gps_tracks', 'time', if_not_exists => TRUE);

CREATE INDEX IF NOT EXISTS idx_gps_time ON gps_tracks (time DESC);

-- ===========================================
-- Node Registry (known devices)
-- ===========================================
CREATE TABLE IF NOT EXISTS nodes (
    mac_address VARCHAR(20) PRIMARY KEY,
    node_id     VARCHAR(20) UNIQUE NOT NULL,
    node_type   VARCHAR(20) NOT NULL,
    name        VARCHAR(100),
    location    VARCHAR(100),
    context     VARCHAR(10) DEFAULT 'vehicle',
    first_seen  TIMESTAMPTZ DEFAULT NOW(),
    last_seen   TIMESTAMPTZ DEFAULT NOW(),
    firmware    VARCHAR(20),
    active      BOOLEAN DEFAULT TRUE
);

-- ===========================================
-- Events Log (commands, alerts, etc.)
-- ===========================================
CREATE TABLE IF NOT EXISTS events (
    time        TIMESTAMPTZ NOT NULL,
    event_type  VARCHAR(20) NOT NULL,  -- 'command', 'alert', 'status'
    source      VARCHAR(50),
    target      VARCHAR(50),
    payload     JSONB,
    context     VARCHAR(10) DEFAULT 'vehicle'
);

SELECT create_hypertable('events', 'time', if_not_exists => TRUE);

-- ===========================================
-- Continuous Aggregates (for dashboards)
-- ===========================================

-- Hourly averages for sensor data
CREATE MATERIALIZED VIEW IF NOT EXISTS sensor_hourly
WITH (timescaledb.continuous) AS
SELECT
    time_bucket('1 hour', time) AS bucket,
    node_id,
    sensor_name,
    AVG(value) AS avg_value,
    MIN(value) AS min_value,
    MAX(value) AS max_value,
    COUNT(*) AS sample_count
FROM sensor_readings
GROUP BY bucket, node_id, sensor_name
WITH NO DATA;

-- Refresh policy: update hourly aggregates every hour
SELECT add_continuous_aggregate_policy('sensor_hourly',
    start_offset => INTERVAL '3 hours',
    end_offset => INTERVAL '1 hour',
    schedule_interval => INTERVAL '1 hour',
    if_not_exists => TRUE);

-- ===========================================
-- Retention Policies
-- ===========================================

-- Keep raw sensor data for 30 days
SELECT add_retention_policy('sensor_readings', INTERVAL '30 days', if_not_exists => TRUE);

-- Keep GPS tracks for 90 days
SELECT add_retention_policy('gps_tracks', INTERVAL '90 days', if_not_exists => TRUE);

-- Keep events for 90 days
SELECT add_retention_policy('events', INTERVAL '90 days', if_not_exists => TRUE);

-- ===========================================
-- Helper Functions
-- ===========================================

-- Get latest reading for each sensor
CREATE OR REPLACE VIEW latest_readings AS
SELECT DISTINCT ON (node_id, sensor_name)
    time,
    node_id,
    node_type,
    sensor_name,
    value,
    unit
FROM sensor_readings
ORDER BY node_id, sensor_name, time DESC;

-- Get current vehicle state (all latest readings)
CREATE OR REPLACE FUNCTION get_vehicle_state()
RETURNS TABLE (
    sensor_name VARCHAR,
    value DOUBLE PRECISION,
    unit VARCHAR,
    age_seconds DOUBLE PRECISION
) AS $$
    SELECT
        sensor_name,
        value,
        unit,
        EXTRACT(EPOCH FROM (NOW() - time)) AS age_seconds
    FROM latest_readings
    WHERE context = 'vehicle'
    ORDER BY sensor_name;
$$ LANGUAGE SQL;
