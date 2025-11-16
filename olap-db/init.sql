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
ORDER BY (user_id, created_at);

INSERT INTO emg_sensor_data
SELECT *
FROM file('/var/lib/clickhouse/user_files/olap.csv', 'CSV');

CREATE TABLE IF NOT EXISTS cdc_customers_raw (
    "schema" String,
    payload String
) ENGINE = Kafka()
SETTINGS 
    kafka_broker_list = 'kafka-broker:9092',
    kafka_topic_list = 'customers',
    kafka_group_name = 'clickhouse-cdc-customers',
    kafka_format = 'JSON',
    kafka_num_consumers = 1,
    kafka_commit_every_batch = 1,
    kafka_skip_broken_messages = 1,
    kafka_max_rows_per_message = 1;

CREATE TABLE IF NOT EXISTS cdc_customers_storage (
    id UInt32,
    name String,
    email String,
    age Decimal(5,2),
    gender String,
    country String,
    address String,
    phone Nullable(String)
) ENGINE = MergeTree()
ORDER BY (id);

CREATE MATERIALIZED VIEW IF NOT EXISTS cdc_customers_mv 
TO cdc_customers_storage
AS SELECT
    JSONExtractInt(payload, 'id') AS id,
    JSONExtractString(payload, 'name') AS name,
    JSONExtractString(payload, 'email') AS email,
    JSONExtractInt(payload, 'age') AS age,
    JSONExtractString(payload, 'gender') AS gender,
    JSONExtractString(payload, 'country') AS country,
    JSONExtractString(payload, 'address') AS address,
    JSONExtractString(payload, 'phone') AS phone
FROM cdc_customers_raw;

CREATE TABLE IF NOT EXISTS report_vitrine (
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

CREATE MATERIALIZED VIEW IF NOT EXISTS report_vitrine_mv 
TO report_vitrine
AS SELECT
    c.id AS user_id,
    c.name AS name,
    c.phone AS phone,
    c.email AS email,
    s.prosthesis_type AS prosthesis_type,
    s.muscle_group AS muscle_group,
    s.signal_frequency AS signal_frequency,
    s.signal_duration AS signal_duration,
    s.signal_amplitude AS signal_amplitude,
    s.signal_time AS signal_time
FROM cdc_customers_storage c
LEFT JOIN emg_sensor_data s ON c.id = s.user_id;