-- =====================================================================
-- COLPORCASH (CanvasserCash) - SCRIPT CONSOLIDADO POSTGRESQL
-- Orden de creación respeta las llaves foráneas.
-- Orden de ejecución completo:
--   1. dataBase.sql        (este archivo: tablas)
--   2. seedPermissions.sql
--   3. seedRoles.sql
--   4. seedUsers.sql
--   5. seedMenus.sql
--   6. seedMenuRoles.sql
--   7. seedCampaign.sql    (campaña inicial con los valores y equipos del Excel)
--   8. demoData.sql        (opcional: colportores, reportes, premios y canjes de prueba)
-- =====================================================================

-- =====================================================================
-- SEGURIDAD (idéntico a CheckInvoice)
-- =====================================================================

CREATE TABLE permission (
    permission_id BIGSERIAL PRIMARY KEY,
    code VARCHAR(100) NOT NULL,
    name VARCHAR(100) NOT NULL,
    description VARCHAR(255),
    module VARCHAR(50) NOT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    CONSTRAINT uq_permission_code UNIQUE (code)
);


CREATE TABLE app_user (
    app_user_id BIGSERIAL PRIMARY KEY,
    first_name VARCHAR(100) NOT NULL,
    last_name VARCHAR(100) NOT NULL,
    email VARCHAR(150) NOT NULL,
    username VARCHAR(50) NOT NULL,
    password_hash VARCHAR(255) NOT NULL,
    last_login TIMESTAMP,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    created_by BIGINT,
    updated_at TIMESTAMP,
    updated_by BIGINT,
    CONSTRAINT uq_app_user_email UNIQUE (email),
    CONSTRAINT uq_app_user_username UNIQUE (username),
    CONSTRAINT fk_app_user_created_by FOREIGN KEY (created_by) REFERENCES app_user(app_user_id),
    CONSTRAINT fk_app_user_updated_by FOREIGN KEY (updated_by) REFERENCES app_user(app_user_id)
);



CREATE TABLE role (
    role_id BIGSERIAL PRIMARY KEY,
    name VARCHAR(50) NOT NULL,
    description VARCHAR(255),
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    created_by BIGINT,
    updated_at TIMESTAMP,
    updated_by BIGINT,
    CONSTRAINT uq_role_name UNIQUE (name),
    CONSTRAINT fk_role_created_by FOREIGN KEY (created_by) REFERENCES app_user(app_user_id),
    CONSTRAINT fk_role_updated_by FOREIGN KEY (updated_by) REFERENCES app_user(app_user_id)
);

CREATE TABLE refresh_token (
    refresh_token_id BIGSERIAL PRIMARY KEY,
    app_user_id BIGINT NOT NULL,
    token VARCHAR(500) NOT NULL,
    expires_at TIMESTAMP NOT NULL,
    is_revoked BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    created_ip VARCHAR(50),
    CONSTRAINT fk_refresh_token_app_user FOREIGN KEY (app_user_id) REFERENCES app_user(app_user_id) ON DELETE CASCADE,
    CONSTRAINT uq_refresh_token_token UNIQUE (token)
);


CREATE TABLE audit_log (
    audit_log_id BIGSERIAL PRIMARY KEY,
    app_user_id BIGINT,
    table_name VARCHAR(100) NOT NULL,
    record_id BIGINT,
    log_date TIMESTAMP NOT NULL DEFAULT NOW(),
    action VARCHAR(20) NOT NULL,
    CONSTRAINT fk_audit_log_app_user FOREIGN KEY (app_user_id) REFERENCES app_user(app_user_id)
);

CREATE INDEX idx_audit_log_app_user ON audit_log(app_user_id);
CREATE INDEX idx_audit_log_table_name ON audit_log(table_name);

-- =====================================================================
-- Relaciones usuario-rol-permiso y menú
-- =====================================================================

CREATE TABLE app_user_role (
    app_user_role_id BIGSERIAL PRIMARY KEY,
    app_user_id BIGINT NOT NULL,
    role_id BIGINT NOT NULL,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    created_by BIGINT,
    CONSTRAINT fk_app_user_role_app_user FOREIGN KEY (app_user_id) REFERENCES app_user(app_user_id) ON DELETE CASCADE,
    CONSTRAINT fk_app_user_role_role FOREIGN KEY (role_id) REFERENCES role(role_id) ON DELETE CASCADE,
    CONSTRAINT fk_app_user_role_created_by FOREIGN KEY (created_by) REFERENCES app_user(app_user_id),
    CONSTRAINT uq_app_user_role UNIQUE (app_user_id, role_id)
);

CREATE INDEX idx_app_user_role_app_user ON app_user_role(app_user_id);
CREATE INDEX idx_app_user_role_role ON app_user_role(role_id);

CREATE TABLE role_permission (
    role_permission_id BIGSERIAL PRIMARY KEY,
    role_id BIGINT NOT NULL,
    permission_id BIGINT NOT NULL,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    created_by BIGINT,
    CONSTRAINT fk_role_permission_role FOREIGN KEY (role_id) REFERENCES role(role_id) ON DELETE CASCADE,
    CONSTRAINT fk_role_permission_permission FOREIGN KEY (permission_id) REFERENCES permission(permission_id) ON DELETE CASCADE,
    CONSTRAINT fk_role_permission_created_by FOREIGN KEY (created_by) REFERENCES app_user(app_user_id),
    CONSTRAINT uq_role_permission UNIQUE (role_id, permission_id)
);

CREATE INDEX idx_role_permission_role ON role_permission(role_id);
CREATE INDEX idx_role_permission_permission ON role_permission(permission_id);

CREATE TABLE menu (
    menu_id BIGSERIAL PRIMARY KEY,
    name VARCHAR(100) NOT NULL,
    translation_key VARCHAR(100),
    route VARCHAR(150),
    icon VARCHAR(50),
    parent_menu_id BIGINT,
    display_order INT NOT NULL DEFAULT 0,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    permission_id BIGINT,
    CONSTRAINT fk_menu_parent FOREIGN KEY (parent_menu_id) REFERENCES menu(menu_id) ON DELETE CASCADE,
    CONSTRAINT fk_menu_permission FOREIGN KEY (permission_id) REFERENCES permission(permission_id),
    CONSTRAINT uq_menu_name UNIQUE (name)
);

CREATE INDEX idx_menu_parent ON menu(parent_menu_id);
CREATE INDEX idx_menu_permission ON menu(permission_id);

CREATE TABLE menu_role (
    menu_role_id BIGSERIAL PRIMARY KEY,
    menu_id BIGINT NOT NULL,
    role_id BIGINT NOT NULL,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    CONSTRAINT fk_menu_role_menu FOREIGN KEY (menu_id) REFERENCES menu(menu_id) ON DELETE CASCADE,
    CONSTRAINT fk_menu_role_role FOREIGN KEY (role_id) REFERENCES role(role_id) ON DELETE CASCADE,
    CONSTRAINT uq_menu_role UNIQUE (menu_id, role_id)
);

CREATE INDEX idx_menu_role_menu ON menu_role(menu_id);
CREATE INDEX idx_menu_role_role ON menu_role(role_id);

-- =====================================================================
-- COLPORCASH
-- =====================================================================

-- Campaña: cada una tiene su tabla de valores (hoja "Configuracion" del Excel).
CREATE TABLE campaign (
    campaign_id BIGSERIAL PRIMARY KEY,
    name VARCHAR(150) NOT NULL,
    start_date DATE NOT NULL,
    end_date DATE,
    hour_value NUMERIC(12,2) NOT NULL DEFAULT 0,          -- 1 hora trabajada
    presentation_value NUMERIC(12,2) NOT NULL DEFAULT 0,  -- 1 presentación realizada
    book_value NUMERIC(12,2) NOT NULL DEFAULT 0,          -- 1 libro entregado
    bonus_value NUMERIC(12,2) NOT NULL DEFAULT 0,         -- bono extra
    bonus_goal VARCHAR(255),                              -- texto de la meta del bono
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    CONSTRAINT ck_campaign_dates CHECK (end_date IS NULL OR end_date >= start_date)
);

-- Equipos participantes de una campaña.
CREATE TABLE team (
    team_id BIGSERIAL PRIMARY KEY,
    campaign_id BIGINT NOT NULL,
    name VARCHAR(100) NOT NULL,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    CONSTRAINT fk_team_campaign FOREIGN KEY (campaign_id) REFERENCES campaign(campaign_id),
    CONSTRAINT uq_team_campaign_name UNIQUE (campaign_id, name)
);

CREATE INDEX idx_team_campaign ON team(campaign_id);

-- Líderes de cada equipo (usuarios "Lider de Equipo"). Un equipo puede tener varios líderes y un
-- usuario puede liderar varios equipos. Al borrar el equipo se van sus líderes; un usuario que
-- lidera un equipo no se puede borrar (se desactiva).
CREATE TABLE team_leader (
    team_id BIGINT NOT NULL,
    app_user_id BIGINT NOT NULL,
    CONSTRAINT pk_team_leader PRIMARY KEY (team_id, app_user_id),
    CONSTRAINT fk_team_leader_team FOREIGN KEY (team_id) REFERENCES team(team_id) ON DELETE CASCADE,
    CONSTRAINT fk_team_leader_user FOREIGN KEY (app_user_id) REFERENCES app_user(app_user_id)
);

CREATE INDEX idx_team_leader_user ON team_leader(app_user_id);

-- Colportores (hoja "Cuenta Individual").
CREATE TABLE canvasser (
    canvasser_id BIGSERIAL PRIMARY KEY,
    team_id BIGINT NOT NULL,
    full_name VARCHAR(150) NOT NULL,
    document_number VARCHAR(30),
    phone VARCHAR(30),
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    CONSTRAINT fk_canvasser_team FOREIGN KEY (team_id) REFERENCES team(team_id)
);

CREATE INDEX idx_canvasser_team ON canvasser(team_id);

-- Reportes diarios (hoja "Reportes Diarios"). earned_cash lo calcula el backend.
CREATE TABLE daily_report (
    daily_report_id BIGSERIAL PRIMARY KEY,
    canvasser_id BIGINT NOT NULL,
    report_date DATE NOT NULL,
    hours NUMERIC(6,2) NOT NULL DEFAULT 0,
    presentations INT NOT NULL DEFAULT 0,
    books INT NOT NULL DEFAULT 0,
    has_bonus BOOLEAN NOT NULL DEFAULT FALSE,
    earned_cash NUMERIC(12,2) NOT NULL DEFAULT 0,
    notes VARCHAR(255),
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    created_by BIGINT,
    CONSTRAINT fk_daily_report_canvasser FOREIGN KEY (canvasser_id) REFERENCES canvasser(canvasser_id),
    CONSTRAINT fk_daily_report_created_by FOREIGN KEY (created_by) REFERENCES app_user(app_user_id),
    CONSTRAINT uq_daily_report_canvasser_date UNIQUE (canvasser_id, report_date),
    CONSTRAINT ck_daily_report_values CHECK (hours >= 0 AND hours <= 24 AND presentations >= 0 AND books >= 0)
);

CREATE INDEX idx_daily_report_date ON daily_report(report_date);

-- Premios de la tienda (se canjean con ColporCash).
CREATE TABLE prize (
    prize_id BIGSERIAL PRIMARY KEY,
    campaign_id BIGINT NOT NULL,
    name VARCHAR(150) NOT NULL,
    description VARCHAR(255),
    price NUMERIC(12,2) NOT NULL,
    stock INT,                    -- NULL = sin límite
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    CONSTRAINT fk_prize_campaign FOREIGN KEY (campaign_id) REFERENCES campaign(campaign_id),
    CONSTRAINT ck_prize_values CHECK (price > 0 AND (stock IS NULL OR stock >= 0))
);

CREATE INDEX idx_prize_campaign ON prize(campaign_id);

-- Canjes ("ColporCash Canjeados"): descuentan el saldo del colportor.
CREATE TABLE redemption (
    redemption_id BIGSERIAL PRIMARY KEY,
    canvasser_id BIGINT NOT NULL,
    prize_id BIGINT NOT NULL,
    quantity INT NOT NULL,
    unit_price NUMERIC(12,2) NOT NULL,
    total NUMERIC(12,2) NOT NULL,
    redemption_date DATE NOT NULL,
    notes VARCHAR(255),
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    created_by BIGINT,
    CONSTRAINT fk_redemption_canvasser FOREIGN KEY (canvasser_id) REFERENCES canvasser(canvasser_id),
    CONSTRAINT fk_redemption_prize FOREIGN KEY (prize_id) REFERENCES prize(prize_id),
    CONSTRAINT fk_redemption_created_by FOREIGN KEY (created_by) REFERENCES app_user(app_user_id),
    CONSTRAINT ck_redemption_quantity CHECK (quantity > 0)
);

CREATE INDEX idx_redemption_canvasser ON redemption(canvasser_id);
CREATE INDEX idx_redemption_prize ON redemption(prize_id);
