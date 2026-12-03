-- =========================================================
--  Ceres AI Manager - Pasarela de IA con límite diario por usuario
--  Script de inicialización para PostgreSQL
--  (se ejecuta automáticamente al montarlo en
--   /docker-entrypoint-initdb.d/ del contenedor postgres)
-- =========================================================

DROP TABLE IF EXISTS usage_records;
DROP TABLE IF EXISTS api_keys;
DROP TABLE IF EXISTS ai_models;
DROP TABLE IF EXISTS users;
DROP TABLE IF EXISTS plans;

-- ---------------------------------------------------------
-- Planes: definen el límite diario de tokens de cada usuario
-- ---------------------------------------------------------
CREATE TABLE plans (
    id                 SERIAL        PRIMARY KEY,
    name               VARCHAR(50)   NOT NULL UNIQUE,
    daily_token_limit  INT           NOT NULL CHECK (daily_token_limit > 0),
    monthly_price      DECIMAL(8, 2) NOT NULL DEFAULT 0 CHECK (monthly_price >= 0),
    is_active          BOOLEAN       NOT NULL DEFAULT TRUE,
    created_at         TIMESTAMPTZ   NOT NULL DEFAULT NOW()
);

-- ---------------------------------------------------------
-- Usuarios: cada usuario pertenece a un plan
-- ---------------------------------------------------------
CREATE TABLE users (
    id          SERIAL        PRIMARY KEY,
    name        VARCHAR(100)  NOT NULL,
    email       VARCHAR(150)  NOT NULL UNIQUE,
    is_active   BOOLEAN       NOT NULL DEFAULT TRUE,
    plan_id     INT           NOT NULL REFERENCES plans(id) ON DELETE RESTRICT,
    created_at  TIMESTAMPTZ   NOT NULL DEFAULT NOW()
);

-- ---------------------------------------------------------
-- Modelos de IA que la pasarela permite usar y su precio
-- (precios en dólares por millón de tokens)
-- ---------------------------------------------------------
CREATE TABLE ai_models (
    id                         SERIAL         PRIMARY KEY,
    identifier                 VARCHAR(100)   NOT NULL UNIQUE,
    display_name               VARCHAR(100)   NOT NULL,
    provider                   VARCHAR(50)    NOT NULL,
    input_price_per_million    DECIMAL(10, 4) NOT NULL CHECK (input_price_per_million >= 0),
    output_price_per_million   DECIMAL(10, 4) NOT NULL CHECK (output_price_per_million >= 0),
    context_window             INT            NOT NULL CHECK (context_window > 0),
    is_active                  BOOLEAN        NOT NULL DEFAULT TRUE,
    created_at                 TIMESTAMPTZ    NOT NULL DEFAULT NOW()
);

-- ---------------------------------------------------------
-- Claves de API: se guarda solo el hash SHA-256 de la clave
-- ---------------------------------------------------------
CREATE TABLE api_keys (
    id            SERIAL        PRIMARY KEY,
    user_id       INT           NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    name          VARCHAR(100)  NOT NULL,
    hint          VARCHAR(30)   NOT NULL,
    hash          CHAR(64)      NOT NULL UNIQUE,
    is_active     BOOLEAN       NOT NULL DEFAULT TRUE,
    created_at    TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    expires_at    TIMESTAMPTZ   NULL,
    last_used_at  TIMESTAMPTZ   NULL
);

-- ---------------------------------------------------------
-- Consumos: cada petición atendida por la pasarela
-- ---------------------------------------------------------
CREATE TABLE usage_records (
    id             SERIAL          PRIMARY KEY,
    api_key_id     INT             NOT NULL REFERENCES api_keys(id) ON DELETE CASCADE,
    ai_model_id    INT             NOT NULL REFERENCES ai_models(id) ON DELETE RESTRICT,
    input_tokens   INT             NOT NULL CHECK (input_tokens >= 0),
    output_tokens  INT             NOT NULL CHECK (output_tokens >= 0),
    cost           DECIMAL(12, 6)  NOT NULL DEFAULT 0 CHECK (cost >= 0),
    duration_ms    INT             NOT NULL DEFAULT 0 CHECK (duration_ms >= 0),
    created_at     TIMESTAMPTZ     NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_users_plan          ON users(plan_id);
CREATE INDEX idx_api_keys_user       ON api_keys(user_id);
CREATE INDEX idx_usage_api_key       ON usage_records(api_key_id);
CREATE INDEX idx_usage_ai_model      ON usage_records(ai_model_id);
CREATE INDEX idx_usage_created_at    ON usage_records(created_at);

-- ---------------------------------------------------------
-- Datos de ejemplo
-- ---------------------------------------------------------
INSERT INTO plans (name, daily_token_limit, monthly_price, is_active) VALUES
    ('Gratis',     10000,  0.00, TRUE),
    ('Básico',    100000,  9.99, TRUE),
    ('Pro',      1000000, 29.99, TRUE),
    ('Empresa',  5000000, 99.00, FALSE);

INSERT INTO users (name, email, is_active, plan_id) VALUES
    ('Ana García',   'ana@example.com',   TRUE,  3),
    ('Luis Pérez',   'luis@example.com',  TRUE,  2),
    ('Marta López',  'marta@example.com', FALSE, 1),
    ('Pablo Ruiz',   'pablo@example.com', TRUE,  1);

INSERT INTO ai_models (identifier, display_name, provider, input_price_per_million, output_price_per_million, context_window, is_active) VALUES
    ('claude-opus-5-5',   'Claude Opus 5.5',   'Anthropic', 4.0000, 20.0000, 1000000, TRUE),
    ('claude-sonnet-5-5', 'Claude Sonnet 5.5', 'Anthropic', 2.0000, 10.0000, 1000000, TRUE),
    ('claude-haiku-5-5',  'Claude Haiku 5.5',  'Anthropic', 0.1000,  0.5000, 1000000, TRUE),
    ('claude-fable-5-2',  'Claude Fable 5.2',  'Anthropic', 8.0000, 40.0000, 1000000, FALSE);

-- Claves de prueba (solo para desarrollo). La clave en claro de cada una:
--   1 Ana      sk-ceres-demo-ana-0000000000000001
--   2 Luis     sk-ceres-demo-luis-000000000000002
--   3 Marta    sk-ceres-demo-marta-00000000000003   (usuario desactivado)
--   4 Pablo    sk-ceres-demo-pablo-00000000000004   (ya ha agotado el límite de hoy)
--   5 Ana      sk-ceres-demo-ana-revocada-0000005   (clave revocada)
INSERT INTO api_keys (user_id, name, hint, hash, is_active) VALUES
    (1, 'Portátil',        'sk-ceres-…0001', '411052d346f83f29b7de7a2e52b883635e7ae6a4a58dff98bf730d93a13ee452', TRUE),
    (2, 'Bot de Discord',  'sk-ceres-…0002', '255ab4cddd902659a06ba75f9bd0185aee8f0234d8f13acc17b83653275c86e3', TRUE),
    (3, 'Pruebas',         'sk-ceres-…0003', '01778bc2a3b1955b8767f8f246273f53340e41b93d27c011ec33c049eafe5c59', TRUE),
    (4, 'Script personal', 'sk-ceres-…0004', '4b7beeb25689bd1305e40b35b946cbec94a3ca1c53ca0387fec9eacaba65d11f', TRUE),
    (1, 'Clave antigua',   'sk-ceres-…0005', '850f755badb8167074c45ab9060e9ecd44335d48f20abe8a3bb0f77bcaf38156', FALSE);

-- Consumos de ejemplo; el coste se calcula con el precio del modelo
INSERT INTO usage_records (api_key_id, ai_model_id, input_tokens, output_tokens, cost, duration_ms, created_at)
SELECT u.api_key, u.model, u.input, u.output,
       (u.input * m.input_price_per_million + u.output * m.output_price_per_million) / 1000000,
       u.duration, NOW() - u.ago
FROM (VALUES
    (1, 1,  1200,  800, 3100, INTERVAL '3 days'),
    (1, 2,  5400, 2100, 2400, INTERVAL '2 days'),
    (1, 2,   900,  450, 1300, INTERVAL '5 hours'),
    (1, 3, 15000, 1200,  900, INTERVAL '1 hour'),
    (2, 2,  3000, 1500, 2000, INTERVAL '1 day'),
    (2, 3,   800,  300,  600, INTERVAL '2 hours'),
    (3, 3,   500,  200,  500, INTERVAL '4 days'),
    (4, 3,  6000, 4050, 1800, INTERVAL '30 minutes')
) AS u(api_key, model, input, output, duration, ago)
JOIN ai_models m ON m.id = u.model;
