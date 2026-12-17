-- Savior.Modules.ApiSalary — salary components (earnings/deductions)
CREATE TABLE IF NOT EXISTS salary_components (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    structure_id TEXT NOT NULL,
    component_type TEXT NOT NULL CHECK (component_type IN ('earning', 'deduction')),
    component_name TEXT NOT NULL,
    amount_type TEXT NOT NULL CHECK (amount_type IN ('fixed', 'percentage')),
    value NUMERIC(12,2) NOT NULL DEFAULT 0,
    is_active BOOLEAN NOT NULL DEFAULT true,
    tenant_id TEXT NOT NULL DEFAULT 'T20261215000001',
    created_id TEXT,
    created_date TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS idx_salary_components_structure ON salary_components(structure_id);
CREATE INDEX IF NOT EXISTS idx_salary_components_tenant ON salary_components(tenant_id);
