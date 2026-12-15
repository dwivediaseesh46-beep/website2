import { useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { useSavior } from '../context/SaviorContext';
import type { AuthUser } from '../context/SaviorContext';

type MenuItem = { to: string; label: string };

function userRole(user: AuthUser | null): string {
  if (!user) return 'public';
  if (user.role === 'tenantadmin' || user.role === 'admin') return 'admin';
  if (user.profileType === 'visitor' || user.role === 'visitor') return 'visitor';
  if (user.profileType === 'recruitment') return 'recruitment';
  if (user.role === 'viewer') return 'customer';
  return 'public';
}

function adminMenu(): MenuItem[] {
  return [{ to: '/settings', label: 'Admin Console' }];
}

function visitorMenu(): MenuItem[] {
  return [{ to: '/visitor-pass', label: 'Visitor Pass' }];
}

function recruitmentMenu(): MenuItem[] {
  return [{ to: '/recruitment-portal', label: 'Recruitment Portal' }];
}

function customerMenu(): MenuItem[] {
  return [
    { to: '/crm', label: 'CRM' },
    { to: '/support-sales-desk', label: 'Support & Sales Desk' },
    { to: '/amc-support-portal', label: 'AMC Support Portal' },
    { to: '/contact-us', label: 'Contact Us' },
  ];
}

function publicMenu(): MenuItem[] {
  return [
    { to: '/', label: 'Home' },
    { to: '/readers-catalog', label: 'Hardware & Readers' },
    { to: '/ai-solutions-catalog', label: 'AI & ZTA Suite' },
    { to: '/solutions-case-studies', label: 'Industry Use Cases' },
    { to: '/clients-solutions', label: 'Enterprise Clients' },
    { to: '/about-us', label: 'About & Heritage' },
    { to: '/careers', label: 'Careers' },
    { to: '/contact-us', label: 'Contact Us' },
  ];
}

export function Header() {
  const [mobileOpen, setMobileOpen] = useState(false);
  const [openGroup, setOpenGroup] = useState<string | null>(null);
  const { openAiDrawer, currentUser } = useSavior();
  const location = useLocation();

  const role = userRole(currentUser);
  const isAdmin = role === 'admin';
  const allPages = role === 'public' ? publicMenu() : role === 'admin' ? adminMenu() : role === 'visitor' ? visitorMenu() : role === 'recruitment' ? recruitmentMenu() : customerMenu();

  const isActive = (path: string) => location.pathname === path;

  const desktopGroup = (label: string, items: MenuItem[], key: string) => {
    const active = items.some((item) => isActive(item.to));
    const isOpen = openGroup === key;
    return (
      <div
        key={key}
        className="relative group inline-block"
        onMouseEnter={() => setOpenGroup(key)}
        onMouseLeave={() => setOpenGroup(null)}
      >
        <button
          type="button"
          className={`font-label text-label-lg whitespace-nowrap shrink-0 transition-colors duration-state-change flex items-center gap-1 ${
            active || isOpen
              ? 'text-primary border-b-2 border-primary pb-1'
              : 'text-on-surface-variant hover:text-on-surface'
          }`}
          aria-expanded={isOpen}
          aria-haspopup="menu"
        >
          {label}
          <span className="material-symbols-outlined text-xs text-on-surface-variant/60">
            {isOpen ? 'expand_less' : 'arrow_drop_down'}
          </span>
        </button>
        {isOpen && (
          <div
            onMouseEnter={() => setOpenGroup(key)}
            className="absolute top-full left-0 w-48 bg-surface border border-outline-variant rounded-lg shadow-xl p-1 z-50"
            role="menu"
          >
            {items.map((item) => (
              <Link
                key={item.to}
                to={item.to}
                role="menuitem"
                className={`block px-3 py-2 text-sm font-label transition-colors duration-state-change ${
                  isActive(item.to)
                    ? 'bg-primary/10 text-primary'
                    : 'text-on-surface-variant hover:bg-surface-container hover:text-primary'
                }`}
              >
                {item.label}
              </Link>
            ))}
          </div>
        )}
      </div>
    );
  };

  const publicGroups = [
    { label: 'About Us', items: [{ to: '/about-us', label: 'About & Heritage' }, { to: '/leadership', label: 'Leadership' }, { to: '/careers', label: 'Careers' }, { to: '/employee-zone', label: 'Employee Zone' }], key: 'about-us' },
    { label: 'Solutions', items: publicMenu().filter(i => i.to !== '/'), key: 'solutions' },
    { label: 'Support', items: [{ to: '/amc-support-portal', label: 'AMC Support Portal' }, { to: '/support-sales-desk', label: 'Support & Sales Desk' }], key: 'support' },
  ];

  return (
    <header className="sticky top-0 z-30 bg-surface-container-lowest/90 backdrop-blur-md border-b border-outline-variant/80">
      <div className="max-w-7xl mx-auto px-page-margin h-16 flex items-center justify-between gap-8">
        <Link
          to="/"
          onClick={() => setMobileOpen(false)}
          className="inline-flex items-center gap-2.5 whitespace-nowrap shrink-0"
        >
          <span className="inline-flex items-center justify-center w-8 h-8 rounded-md bg-primary text-on-primary">
            <span className="material-symbols-outlined text-title-md" aria-hidden="true">
              shield_lock
            </span>
          </span>
          <span className="font-headline text-title-lg tracking-tight text-on-surface">
            SAVIOR
          </span>
        </Link>

        {role === 'public' ? (
          <nav aria-label="Primary navigation" className="hidden lg:flex items-center gap-7">
            <Link
              to="/"
              className={`font-label text-label-lg whitespace-nowrap shrink-0 transition-colors duration-state-change border-b-2 py-1 ${
                isActive('/')
                  ? 'border-primary text-primary'
                  : 'border-transparent text-on-surface-variant hover:text-on-surface hover:border-outline-variant'
              }`}
            >
              Home
            </Link>
            {publicGroups.map((group) => desktopGroup(group.label, group.items, group.key))}
            <Link
              to="/contact-us"
              className={`font-label text-label-lg whitespace-nowrap shrink-0 transition-colors duration-state-change border-b-2 py-1 ${
                isActive('/contact-us')
                  ? 'border-primary text-primary'
                  : 'border-transparent text-on-surface-variant hover:text-on-surface hover:border-outline-variant'
              }`}
            >
              Contact Us
            </Link>
          </nav>
        ) : (
          <nav aria-label="Primary navigation" className="hidden lg:flex items-center gap-7">
            {allPages.map((item) => (
              <Link
                key={item.to}
                to={item.to}
                className={`font-label text-label-lg whitespace-nowrap shrink-0 transition-colors duration-state-change border-b-2 py-1 ${
                  isActive(item.to)
                    ? 'border-primary text-primary'
                    : 'border-transparent text-on-surface-variant hover:text-on-surface hover:border-outline-variant'
                }`}
              >
                {item.label}
              </Link>
            ))}
          </nav>
        )}

        <div className="flex items-center gap-3 shrink-0">
          <button
            type="button"
            onClick={() => openAiDrawer('all-in-one')}
            className="inline-flex items-center justify-center gap-2 px-4 py-2 rounded-md bg-primary text-on-primary font-label text-label-md whitespace-nowrap shrink-0 hover:bg-primary-container transition-colors duration-state-change focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary"
          >
            <span className="material-symbols-outlined text-title-md" aria-hidden="true">
              auto_awesome
            </span>
            <span>Ask SAVIOR AI</span>
          </button>

          <button
            type="button"
            onClick={() => setMobileOpen((prev) => !prev)}
            aria-label="Toggle navigation menu"
            aria-expanded={mobileOpen}
            className="lg:hidden inline-flex items-center justify-center w-10 h-10 rounded-md border border-outline-variant bg-surface-container-low text-on-surface hover:bg-surface-container"
          >
            <span className="material-symbols-outlined text-title-lg" aria-hidden="true">
              {mobileOpen ? 'close' : 'menu'}
            </span>
          </button>
        </div>
      </div>

      {mobileOpen && (
        <nav
          aria-label="Mobile navigation"
          className="lg:hidden border-t border-outline-variant bg-surface-container-lowest px-page-margin py-gutter-md flex flex-col gap-gutter-sm"
        >
          {allPages.map((item) => (
            <Link
              key={item.to}
              to={item.to}
              onClick={() => setMobileOpen(false)}
              className={`block font-label text-label-lg py-1.5 transition-colors duration-state-change ${
                isActive(item.to)
                  ? 'text-primary bg-surface-container'
                  : 'text-on-surface-variant hover:text-primary hover:bg-surface-container'
              }`}
            >
              {item.label}
            </Link>
          ))}
        </nav>
      )}
    </header>
  );
}
