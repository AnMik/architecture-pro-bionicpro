CREATE TABLE IF NOT EXISTS emg_sensor_data (
    user_id UInt32,
    prosthesis_type String,
    muscle_group String,
    signal_frequency UInt32,
    signal_duration UInt32,
    signal_amplitude Decimal(5,2),
    signal_time DateTime
) ENGINE = MergeTree()
ORDER BY (user_id, prosthesis_type, signal_time);

CREATE TABLE IF NOT EXISTS crm_emg_joined (
    user_id UInt32,
    name String,
    phone String,
    email String,
    prosthesis_type Nullable(String),
    muscle_group Nullable(String),
    signal_frequency Nullable(UInt32),
    signal_duration Nullable(UInt32),
    signal_amplitude Nullable(Decimal(5,2)),
    signal_time Nullable(DateTime),
    created_at DateTime DEFAULT now()
) ENGINE = MergeTree()
ORDER BY (user_id, created_at)
PARTITION BY toYYYYMM(created_at);

INSERT INTO emg_sensor_data
SELECT *
FROM file('/var/lib/clickhouse/user_files/olap.csv', 'CSV');