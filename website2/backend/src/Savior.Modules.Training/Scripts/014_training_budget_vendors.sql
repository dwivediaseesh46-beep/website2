-- Savior.Modules.Training — budget, cost tracking, and vendor management
CREATE TABLE IF NOT EXISTS training_budgets (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    fiscal_year TEXT NOT NULL,
    department TEXT,
    cost_center TEXT,
    allocated_amount DECIMAL(14,2) NOT NULL DEFAULT 0,
    currency TEXT NOT NULL DEFAULT 'INR',
    spent_amount DECIMAL(14,2) NOT NULL DEFAULT 0,
    committed_amount DECIMAL(14,2) NOT NULL DEFAULT 0,
    period_start DATE NOT NULL,
    period_end DATE NOT NULL,
    status TEXT NOT NULL DEFAULT 'active' CHECK (status IN ('draft', 'active', 'closed', 'exceeded')),
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TIMESTAMPTZ,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_budgets_tenant_fy_dept
    ON training_budgets(tenant_id, fiscal_year, department) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_budgets_tenant ON training_budgets(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_budgets_fiscal_year ON training_budgets(fiscal_year);
CREATE INDEX IF NOT EXISTS idx_training_budgets_deleted ON training_budgets(deleted_at);

-- Training cost entries
CREATE TABLE IF NOT EXISTS training_costs (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    budget_id UUID NOT NULL REFERENCES training_budgets(id) ON DELETE CASCADE,
    program_id UUID REFERENCES training_programs(id) ON DELETE SET NULL,
    ilt_session_id UUID REFERENCES training_ilt_sessions(id) ON DELETE SET NULL,
    nomination_id UUID REFERENCES training_nominations(id) ON DELETE SET NULL,
    cost_category TEXT NOT NULL CHECK (cost_category IN ('trainer_fee', 'venue', 'travel', 'accommodation', 'materials', 'technology', 'catering', 'external_course', 'certification', 'software_license', 'miscellaneous')),
    vendor_id UUID REFERENCES training_vendors(id) ON DELETE SET NULL,
    description TEXT,
    amount DECIMAL(12,2) NOT NULL,
    currency TEXT NOT NULL DEFAULT 'INR',
    exchange_rate DECIMAL(10,6) DEFAULT 1,
    amount_base_currency DECIMAL(12,2) GENERATED ALWAYS AS (amount * exchange_rate) STORED,
    cost_date DATE NOT NULL,
    invoice_number TEXT,
    invoice_date DATE,
    payment_status TEXT NOT NULL DEFAULT 'pending' CHECK (payment_status IN ('pending', 'approved', 'paid', 'rejected', 'cancelled')),
    approved_by TEXT,
    approved_at TIMESTAMPTZ,
    paid_at TIMESTAMPTZ,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TIMESTAMPTZ,
    deleted_at TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS idx_training_costs_tenant ON training_costs(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_costs_budget ON training_costs(budget_id);
CREATE INDEX IF NOT EXISTS idx_training_costs_program ON training_costs(program_id);
CREATE INDEX IF NOT EXISTS idx_training_costs_session ON training_costs(ilt_session_id);
CREATE INDEX IF NOT EXISTS idx_training_costs_category ON training_costs(cost_category);
CREATE INDEX IF NOT EXISTS idx_training_costs_date ON training_costs(cost_date);
CREATE INDEX IF NOT EXISTS idx_training_costs_deleted ON training_costs(deleted_at);

-- Vendors (external training agencies)
CREATE TABLE IF NOT EXISTS training_vendors (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    legal_name TEXT,
    contact_person TEXT,
    email TEXT,
    phone TEXT,
    address TEXT,
    city TEXT,
    state TEXT,
    country TEXT,
    postal_code TEXT,
    tax_id TEXT,
    gst_number TEXT,
    website TEXT,
    specializations TEXT[],
    certifications JSONB DEFAULT '[]'::jsonb,
    rating DECIMAL(3,2) DEFAULT 0,
    total_engagements INTEGER DEFAULT 0,
    preferred_payment_terms TEXT,
    is_approved BOOLEAN NOT NULL DEFAULT false,
    is_active BOOLEAN NOT NULL DEFAULT true,
    blacklisted BOOLEAN NOT NULL DEFAULT false,
    blacklist_reason TEXT,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TIMESTAMPTZ,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_vendors_tenant_code
    ON training_vendors(tenant_id, lower(code)) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_vendors_tenant ON training_vendors(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_vendors_specializations ON training_vendors USING GIN(specializations);
CREATE INDEX IF NOT EXISTS idx_training_vendors_approved ON training_vendors(is_approved);
CREATE INDEX IF NOT EXISTS idx_training_vendors_deleted ON training_vendors(deleted_at);

-- Vendor contracts
CREATE TABLE IF NOT EXISTS training_vendor_contracts (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    vendor_id UUID NOT NULL REFERENCES training_vendors(id) ON DELETE CASCADE,
    contract_number TEXT NOT NULL,
    title TEXT NOT NULL,
    description TEXT,
    start_date DATE NOT NULL,
    end_date DATE,
    contract_value DECIMAL(14,2),
    currency TEXT DEFAULT 'INR',
    payment_schedule JSONB DEFAULT '{}'::jsonb,
    terms_conditions TEXT,
    status TEXT NOT NULL DEFAULT 'active' CHECK (status IN ('draft', 'active', 'expired', 'terminated', 'renewed')),
    signed_by_vendor_at TIMESTAMPTZ,
    signed_by_company_at TIMESTAMPTZ,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_id TEXT,
    updated_date TIMESTAMPTZ,
    created_at TEXT NOT NULL,
    updated_at TIMESTAMPTZ,
    deleted_at TIMESTAMPTZ
);

CREATE UNIQUE INDEX IF NOT EXISTS uq_training_vendor_contracts_vendor_number
    ON training_vendor_contracts(vendor_id, contract_number) WHERE deleted_at IS NULL;
CREATE INDEX IF NOT EXISTS idx_training_vendor_contracts_tenant ON training_vendor_contracts(tenant_id);
CREATE INDEX IF NOT EXISTS idx_training_vendor_contracts_vendor ON training_vendor_contracts(vendor_id);
CREATE INDEX IF NOT EXISTS idx_training_vendor_contracts_status ON training_vendor_contracts(status);
CREATE INDEX IF NOT EXISTS idx_training_vendor_contracts_deleted ON training_vendor_contracts(deleted_at);