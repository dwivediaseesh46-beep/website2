-- Savior.Modules.Training — seed training programs (idempotent)
-- Tenant: T20261215000001 (default)
-- Actor: system seed
-- Date: 2026-12-18

INSERT INTO training_programs (
    id, code, title, category, description, agenda, prerequisites,
    trainer, mode, duration_hours, scheduled_date, scheduled_time, venue,
    seats, enrolled_count, is_active, is_published, tenant_id,
    created_id, updated_id, created_date, updated_date, created_at, updated_at
) VALUES
-- Technical Training
(
    gen_random_uuid(), 'TRN-TECH-001', 'ZTA Fundamentals & DPDP Compliance',
    'Technical', 'Zero Trust Architecture fundamentals and DPDP Act compliance for all staff.',
    'Day 1: ZTA Principles, Micro-segmentation, Identity-based access
Day 2: DPDP Act Overview, Data Processing Consent, Data Principal Rights
Day 3: Implementation Workshop, Policy Configuration, Q&A',
    'Basic understanding of networking and security concepts',
    'Amit Sharma', 'Hybrid', 16,
    CURRENT_DATE + INTERVAL '7 days', '09:30 AM IST', 'Okhla HQ, Training Room A',
    30, 0, true, true, 'T20261215000001',
    'system', 'system', NOW(), NOW(),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')
),
(
    gen_random_uuid(), 'TRN-TECH-002', 'Advanced Biometric Integration',
    'Technical', 'Deep-dive into FT-1xxx/FT2xx/FT3xx Face, 8xxx/88xx/89xx Fingerprint, 7xxx/78xx/79xx Turnstile integration.',
    'Session 1: Reader Architecture & Communication Protocols
Session 2: SDK Integration (C#, Java, Python, Node.js)
Session 3: Turnstile & Access Control Integration
Session 4: Troubleshooting & Best Practices',
    'Completed ZTA Fundamentals or 2+ years biometric experience',
    'Priya Nair', 'Online', 8,
    CURRENT_DATE + INTERVAL '14 days', '10:30 AM IST', 'Microsoft Teams',
    25, 0, true, true, 'T20261215000001',
    'system', 'system', NOW(), NOW(),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')
),
(
    gen_random_uuid(), 'TRN-TECH-003', 'SAVIOR API Development & Custom Fields',
    'Technical', 'Building custom integrations with SAVIOR REST APIs and dynamic form fields.',
    'Module 1: API Authentication, Rate Limits, Error Handling
Module 2: Custom Fields Master — Text, Radio, Listbox, Upload, Photo, Signature
Module 3: Webhooks & Real-time Events
Module 4: Hands-on Lab: Build a Custom Portal',
    'Working knowledge of REST APIs and JSON',
    'Rohit Verma', 'Online', 6,
    CURRENT_DATE + INTERVAL '21 days', '02:00 PM IST', 'Zoom',
    20, 0, true, true, 'T20261215000001',
    'system', 'system', NOW(), NOW(),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')
),

-- Compliance Training
(
    gen_random_uuid(), 'TRN-COMP-001', 'DPDP Act 2023 — Data Protection Compliance',
    'Compliance', 'Comprehensive training on Digital Personal Data Protection Act for data processors and controllers.',
    'Part 1: DPDP Act Framework, Definitions & Scope
Part 2: Consent Management, Data Principal Rights
Part 3: Data Breach Notification, DPDP Board
Part 4: Compliance Checklist & Audit Preparation',
    'None',
    'Sunita Rao', 'Classroom', 8,
    CURRENT_DATE + INTERVAL '10 days', '09:30 AM IST', 'Okhla HQ, Conference Hall',
    40, 0, true, true, 'T20261215000001',
    'system', 'system', NOW(), NOW(),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')
),
(
    gen_random_uuid(), 'TRN-COMP-002', 'ISO 27001 & ISO 9001 Internal Auditor',
    'Compliance', 'Internal auditor training for Information Security (ISO 27001) and Quality Management (ISO 9001).',
    'Day 1: ISO 27001:2022 Requirements, Risk Assessment, Statement of Applicability
Day 2: ISO 9001:2015 Requirements, Process Approach, Internal Audit Techniques
Day 3: Audit Planning, Execution, Reporting & Follow-up
Day 4: Practical Audit Simulation',
    'Basic understanding of management systems',
    'Vikram Singh', 'Hybrid', 24,
    CURRENT_DATE + INTERVAL '30 days', '09:30 AM IST', 'Okhla HQ, Training Room B',
    20, 0, true, true, 'T20261215000001',
    'system', 'system', NOW(), NOW(),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')
),

-- Safety Training
(
    gen_random_uuid(), 'TRN-SAF-001', 'Workplace Fire Safety & Emergency Evacuation',
    'Safety', 'Mandatory fire safety training including extinguisher use, evacuation procedures, and assembly points.',
    'Session 1: Fire Triangle, Classes of Fire, Extinguisher Types
Session 2: Emergency Action Plan, Evacuation Routes, Assembly Points
Session 3: Practical: Fire Extinguisher Demo (PASS Technique)
Session 4: Drill: Full Building Evacuation',
    'None',
    'Safety Officer - Rajesh Kumar', 'Classroom', 4,
    CURRENT_DATE + INTERVAL '5 days', '02:00 PM IST', 'Okhla HQ, Ground Floor Lobby',
    50, 0, true, true, 'T20261215000001',
    'system', 'system', NOW(), NOW(),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')
),
(
    gen_random_uuid(), 'TRN-SAF-002', 'Industrial Safety for Field Engineers',
    'Safety', 'Safety protocols for field engineers working at customer sites — PPE, hazard identification, incident reporting.',
    'Module 1: Personal Protective Equipment (PPE) Standards
Module 2: Site Hazard Identification & Risk Assessment (HIRA)
Module 3: Safe Work Method Statements (SWMS)
Module 4: Incident Reporting & Near-Miss Documentation
Module 5: Electrical Safety, Working at Heights, Confined Spaces',
    'None',
    'Mohan Gupta', 'Hybrid', 8,
    CURRENT_DATE + INTERVAL '12 days', '09:30 AM IST', 'Okhla HQ, Training Room A',
    30, 0, true, true, 'T20261215000001',
    'system', 'system', NOW(), NOW(),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')
),

-- Leadership Training
(
    gen_random_uuid(), 'TRN-LEAD-001', 'Leadership Essentials for Team Leads',
    'Leadership', 'Core leadership skills for new and aspiring team leads — delegation, coaching, feedback, and performance management.',
    'Day 1: Leadership Styles, Situational Leadership, Building Trust
Day 2: Effective Delegation, Goal Setting (OKRs/KPIs)
Day 3: Coaching Conversations, GROW Model, Difficult Feedback
Day 4: Team Dynamics, Conflict Resolution, Psychological Safety',
    '1+ year in individual contributor role',
    'Anjali Mehta', 'Classroom', 16,
    CURRENT_DATE + INTERVAL '25 days', '09:30 AM IST', 'Okhla HQ, Executive Training Room',
    15, 0, true, true, 'T20261215000001',
    'system', 'system', NOW(), NOW(),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')
),
(
    gen_random_uuid(), 'TRN-LEAD-002', 'Strategic Decision Making for Managers',
    'Leadership', 'Advanced decision-making frameworks for mid-level managers — data-driven decisions, risk analysis, stakeholder management.',
    'Session 1: Decision Quality Framework, Cognitive Biases
Session 2: Data Analysis for Decisions, Monte Carlo Simulation
Session 3: Risk Assessment, Scenario Planning, Decision Trees
Session 4: Stakeholder Mapping, Communication Strategies, Execution',
    '3+ years management experience or completed Leadership Essentials',
    'Deepak Joshi', 'Online', 12,
    CURRENT_DATE + INTERVAL '40 days', '11:00 AM IST', 'Microsoft Teams',
    20, 0, true, true, 'T20261215000001',
    'system', 'system', NOW(), NOW(),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')
),

-- Soft Skills Training
(
    gen_random_uuid(), 'TRN-SOFT-001', 'Business Communication & Presentation Skills',
    'Soft Skills', 'Effective business communication — email etiquette, meeting facilitation, presentation design, and public speaking.',
    'Session 1: Professional Email Writing, Meeting Etiquette
Session 2: Structuring Presentations, Storytelling with Data
Session 3: Slide Design Principles, Visual Communication
Session 4: Public Speaking Practice, Impromptu Speaking
Session 5: Final Presentations & Peer Feedback',
    'None',
    'Neha Agarwal', 'Hybrid', 10,
    CURRENT_DATE + INTERVAL '18 days', '09:30 AM IST', 'Okhla HQ, Training Room A',
    25, 0, true, true, 'T20261215000001',
    'system', 'system', NOW(), NOW(),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')
),
(
    gen_random_uuid(), 'TRN-SOFT-002', 'Customer Service Excellence',
    'Soft Skills', 'Customer-facing skills for support, sales, and field teams — empathy, active listening, de-escalation, and NPS improvement.',
    'Module 1: Service Mindset, Customer Journey Mapping
Module 2: Active Listening, Empathy Statements, Tone Management
Module 3: De-escalation Techniques, Handling Angry Customers
Module 4: Service Recovery, Turning Complaints into Loyalty
Module 5: NPS & CSAT Measurement, Continuous Improvement',
    'None',
    'Priya Nair', 'Online', 6,
    CURRENT_DATE + INTERVAL '22 days', '02:00 PM IST', 'Zoom',
    30, 0, true, true, 'T20261215000001',
    'system', 'system', NOW(), NOW(),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')
),

-- Product Training
(
    gen_random_uuid(), 'TRN-PROD-001', 'SAVIOR Time Office & Attendance Mastery',
    'Product', 'Complete product training on SAVIOR Time Office — shifts, rosters, leave, overtime, biometric integration, and reports.',
    'Day 1: Product Overview, Architecture, Multi-tenant Setup
Day 2: Shift & Roster Management, Leave Policies, Overtime Rules
Day 3: Biometric Reader Integration (Face, Fingerprint, Turnstile)
Day 4: Mobile App, Geofencing, Face Verification
Day 5: Reports, Analytics, Payroll Export, Troubleshooting',
    'Basic HR domain knowledge',
    'Rohit Verma', 'Hybrid', 20,
    CURRENT_DATE + INTERVAL '28 days', '09:30 AM IST', 'Okhla HQ, Training Room B',
    20, 0, true, true, 'T20261215000001',
    'system', 'system', NOW(), NOW(),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')
),
(
    gen_random_uuid(), 'TRN-PROD-002', 'SAVIOR Payroll & Salary Configuration',
    'Product', 'End-to-end payroll configuration — salary structures, components, tax regimes, statutory compliance, and payroll runs.',
    'Day 1: Salary Structures, Earnings & Deductions Components
Day 2: Tax Regimes (Old vs New), TDS, Professional Tax, ESI, PF
Day 3: Reimbursements, Flexi Benefits, Arrears Processing
Day 4: Payroll Run Workflow, Validation, Payslip Generation
Day 5: Statutory Reports (Form 16, 24Q, 26Q), Year-end Processing',
    'Completed Time Office Mastery or payroll experience',
    'Amit Sharma', 'Hybrid', 20,
    CURRENT_DATE + INTERVAL '45 days', '09:30 AM IST', 'Okhla HQ, Training Room B',
    15, 0, true, true, 'T20261215000001',
    'system', 'system', NOW(), NOW(),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
    TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')
)
ON CONFLICT (tenant_id, lower(code)) WHERE deleted_at IS NULL DO NOTHING;

-- Insert sample sessions for the first program
INSERT INTO training_sessions (
    id, training_id, title, description, trainer, scheduled_date, scheduled_time, venue,
    duration_hours, tenant_id, created_id, created_date
) VALUES
(
    gen_random_uuid(),
    (SELECT id FROM training_programs WHERE code = 'TRN-TECH-001' AND tenant_id = 'T20261215000001' AND deleted_at IS NULL LIMIT 1),
    'Day 1: ZTA Principles & Micro-segmentation',
    'Introduction to Zero Trust Architecture, core principles, and micro-segmentation strategies.',
    'Amit Sharma', CURRENT_DATE + INTERVAL '7 days', '09:30 AM IST', 'Okhla HQ, Training Room A',
    4, 'T20261215000001', 'system', TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')
),
(
    gen_random_uuid(),
    (SELECT id FROM training_programs WHERE code = 'TRN-TECH-001' AND tenant_id = 'T20261215000001' AND deleted_at IS NULL LIMIT 1),
    'Day 2: DPDP Act Compliance Workshop',
    'Hands-on workshop on DPDP Act implementation, consent management, and data principal rights.',
    'Amit Sharma', CURRENT_DATE + INTERVAL '8 days', '09:30 AM IST', 'Okhla HQ, Training Room A',
    4, 'T20261215000001', 'system', TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')
),
(
    gen_random_uuid(),
    (SELECT id FROM training_programs WHERE code = 'TRN-TECH-001' AND tenant_id = 'T20261215000001' AND deleted_at IS NULL LIMIT 1),
    'Day 3: Policy Configuration & Q&A',
    'Configuring ZTA policies in SAVIOR, integration testing, and open Q&A session.',
    'Amit Sharma', CURRENT_DATE + INTERVAL '9 days', '09:30 AM IST', 'Okhla HQ, Training Room A',
    4, 'T20261215000001', 'system', TO_CHAR(NOW() AT TIME ZONE 'utc', 'YYYY-MM-DD"T"HH24:MI:SS"Z"')
)
ON CONFLICT DO NOTHING;