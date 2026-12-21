-- Savior.Modules.Training — organizational hierarchy (tenants, companies, locations, departments, categories, employee bands/grades)

-- Tenants (already exists in identity, but adding training-specific config)
CREATE TABLE IF NOT EXISTS training_tenant_config (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id TEXT NOT NULL UNIQUE,
    tenant_name TEXT NOT NULL,
    display_name TEXT,
    logo_url TEXT,
    primary_color TEXT DEFAULT '#1976d2',
    secondary_color TEXT DEFAULT '#dc004e',
    timezone TEXT NOT NULL DEFAULT 'UTC',
    date_format TEXT DEFAULT 'DD/MM/YYYY',
    time_format TEXT DEFAULT 'HH:mm',
    currency TEXT DEFAULT 'INR',
    language TEXT DEFAULT 'en-US',
    supported_languages TEXT[] DEFAULT ARRAY['en-US'],
    settings JSONB DEFAULT '{}'::jsonb,
    is_active BOOLEAN NOT NULL DEFAULT true,
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TIMESTAMPTZ,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_training_tenant_config_active ON training_tenant_config(is_active) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_tenant_config_deleted ON training_tenant_config(deleted_at);

-- Companies within tenant
CREATE TABLE IF NOT EXISTS training_companies (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id TEXT NOT NULL,
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    legal_name TEXT,
    registration_number TEXT,
    tax_id TEXT,
    gst_number TEXT,
    address_line1 TEXT,
    address_line2 TEXT,
    city TEXT,
    state TEXT,
    country TEXT,
    postal_code TEXT,
    phone TEXT,
    email TEXT,
    website TEXT,
    logo_url TEXT,
    parent_company_id UUID REFERENCES training_companies(id) ON DELETE SET NULL,
    is_head_office BOOLEAN NOT NULL DEFAULT false,
    is_active BOOLEAN NOT NULL DEFAULT true,
    settings JSONB DEFAULT '{}'::jsonb,
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TIMESTAMPTZ,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_companies_tenant_code
    ON training_companies(tenant_id, lower(code)) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_companies_tenant ON training_companies(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_companies_parent ON training_companies(parent_company_id);
CREATE INDEX IF NOT EXISTS idx_training_companies_active ON training_companies(is_active) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_companies_deleted ON training_companies(deleted_at);

-- Locations (physical/virtual offices)
CREATE TABLE IF NOT EXISTS training_locations (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id TEXT NOT NULL,
    company_id UUID NOT NULL REFERENCES training_companies(id) ON DELETE CASCADE,
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    location_type TEXT NOT NULL DEFAULT 'office' CHECK (location_type IN ('office', 'plant', 'warehouse', 'branch', 'virtual', 'client_site', 'training_center')),
    address_line1 TEXT,
    address_line2 TEXT,
    city TEXT,
    state TEXT,
    country TEXT,
    postal_code TEXT,
    phone TEXT,
    email TEXT,
    timezone TEXT DEFAULT 'UTC',
    capacity INTEGER,
    facilities JSONB DEFAULT '[]'::jsonb,
    location_coords POINT,
    parent_location_id UUID REFERENCES training_locations(id) ON DELETE SET NULL,
    is_active BOOLEAN NOT NULL DEFAULT true,
    is_virtual BOOLEAN NOT NULL DEFAULT false,
    settings JSONB DEFAULT '{}'::jsonb,
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TIMESTAMPTZ,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_locations_tenant_company_code
    ON training_locations(tenant_id, company_id, lower(code)) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_locations_tenant ON training_locations(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_locations_company ON training_locations(company_id);
CREATE INDEX IF NOT EXISTS idx_training_locations_type ON training_locations(location_type);
CREATE INDEX IF NOT EXISTS idx_training_locations_parent ON training_locations(parent_location_id);
CREATE INDEX IF NOT EXISTS idx_training_locations_active ON training_locations(is_active) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_locations_deleted ON training_locations(deleted_at);

-- Departments
CREATE TABLE IF NOT EXISTS training_departments (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id TEXT NOT NULL,
    company_id UUID NOT NULL REFERENCES training_companies(id) ON DELETE CASCADE,
    location_id UUID REFERENCES training_locations(id) ON DELETE SET NULL,
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    description TEXT,
    department_type TEXT NOT NULL DEFAULT 'functional' CHECK (department_type IN ('functional', 'project', 'matrix', 'support', 'leadership', 'governance')),
    cost_center TEXT,
    budget_code TEXT,
    manager_user_id TEXT,
    parent_department_id UUID REFERENCES training_departments(id) ON DELETE SET NULL,
    sort_order INTEGER DEFAULT 0,
    is_active BOOLEAN NOT NULL DEFAULT true,
    settings JSONB DEFAULT '{}'::jsonb,
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TIMESTAMPTZ,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_departments_tenant_company_code
    ON training_departments(tenant_id, company_id, lower(code)) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_departments_tenant ON training_departments(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_departments_company ON training_departments(company_id);
CREATE INDEX IF NOT EXISTS idx_training_departments_location ON training_departments(location_id);
CREATE INDEX IF NOT EXISTS idx_training_departments_parent ON training_departments(parent_department_id);
CREATE INDEX IF NOT EXISTS idx_training_departments_manager ON training_departments(manager_user_id);
CREATE INDEX IF NOT EXISTS idx_training_departments_active ON training_departments(is_active) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_departments_deleted ON training_departments(deleted_at);

-- Categories (for training content, programs, etc.)
CREATE TABLE IF NOT EXISTS training_categories (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id TEXT NOT NULL,
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    description TEXT,
    category_type TEXT NOT NULL DEFAULT 'training' CHECK (category_type IN ('training', 'competency', 'certification', 'compliance', 'skill', 'role', 'budget', 'vendor')),
    parent_category_id UUID REFERENCES training_categories(id) ON DELETE SET NULL,
    icon TEXT,
    color TEXT,
    sort_order INTEGER DEFAULT 0,
    is_active BOOLEAN NOT NULL DEFAULT true,
    is_system BOOLEAN NOT NULL DEFAULT false,
    settings JSONB DEFAULT '{}'::jsonb,
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TIMESTAMPTZ,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_categories_tenant_type_code
    ON training_categories(tenant_id, category_type, lower(code)) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_categories_tenant ON training_categories(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_categories_type ON training_categories(category_type);
CREATE INDEX IF NOT EXISTS idx_training_categories_parent ON training_categories(parent_category_id);
CREATE INDEX IF NOT EXISTS idx_training_categories_active ON training_categories(is_active) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_categories_deleted ON training_categories(deleted_at);

-- Employee Bands / Enterprise Grades
CREATE TABLE IF NOT EXISTS training_employee_bands (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id TEXT NOT NULL,
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    display_name TEXT,
    description TEXT,
    band_level INTEGER NOT NULL DEFAULT 1,
    band_type TEXT NOT NULL DEFAULT 'grade' CHECK (band_type IN ('grade', 'level', 'band', 'rank', 'tier', 'class')),
    min_experience_years INTEGER DEFAULT 0,
    max_experience_years INTEGER,
    salary_min DECIMAL(14,2),
    salary_max DECIMAL(14,2),
    currency TEXT DEFAULT 'INR',
    parent_band_id UUID REFERENCES training_employee_bands(id) ON DELETE SET NULL,
    sort_order INTEGER DEFAULT 0,
    is_active BOOLEAN NOT NULL DEFAULT true,
    is_executive BOOLEAN NOT NULL DEFAULT false,
    settings JSONB DEFAULT '{}'::jsonb,
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TIMESTAMPTZ,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_employee_bands_tenant_code
    ON training_employee_bands(tenant_id, lower(code)) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_employee_bands_tenant ON training_employee_bands(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_employee_bands_level ON training_employee_bands(band_level);
CREATE INDEX IF NOT EXISTS idx_training_employee_bands_parent ON training_employee_bands(parent_band_id);
CREATE INDEX IF NOT EXISTS idx_training_employee_bands_active ON training_employee_bands(is_active) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_employee_bands_deleted ON training_employee_bands(deleted_at);

-- Roles/Designations within bands
CREATE TABLE IF NOT EXISTS training_designations (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    tenant_id TEXT NOT NULL,
    band_id UUID NOT NULL REFERENCES training_employee_bands(id) ON DELETE CASCADE,
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    description TEXT,
    department_id UUID REFERENCES training_departments(id) ON DELETE SET NULL,
    job_family TEXT,
    job_function TEXT,
    is_management BOOLEAN NOT NULL DEFAULT false,
    is_leadership BOOLEAN NOT NULL DEFAULT false,
    reports_to_designation_id UUID REFERENCES training_designations(id) ON DELETE SET NULL,
    sort_order INTEGER DEFAULT 0,
    is_active BOOLEAN NOT NULL DEFAULT true,
    settings JSONB DEFAULT '{}'::jsonb,
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TIMESTAMPTZ,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_designations_tenant_band_code
    ON training_designations(tenant_id, band_id, lower(code)) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_designations_tenant ON training_designations(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_designations_band ON training_designations(band_id);
CREATE INDEX IF NOT EXISTS idx_training_designations_department ON training_designations(department_id);
CREATE INDEX IF NOT EXISTS idx_training_designations_reports_to ON training_designations(reports_to_designation_id);
CREATE INDEX IF NOT EXISTS idx_training_designations_active ON training_designations(is_active) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_designations_deleted ON training_designations(deleted_at);