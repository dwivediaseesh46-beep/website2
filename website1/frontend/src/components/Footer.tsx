import { Link } from 'react-router-dom';
import { useSavior } from '../context/SaviorContext';
import { IMAGES } from '../data/saviorData';

export function Footer() {
  const { openAiDrawer } = useSavior();

  return (
    <footer className="bg-inverse-surface text-inverse-on-surface border-t border-white/10">
      <div className="max-w-7xl mx-auto px-page-margin py-gutter-xl grid grid-cols-1 md:grid-cols-4 gap-gutter-xl">
        <div className="flex flex-col gap-gutter-sm">
          <div className="inline-flex items-center self-start bg-white rounded-md px-2.5 py-1.5">
            <img
              src={IMAGES.logo}
              alt="SAVIOR Access and Attendance official logo from saviorstj.com"
              referrerPolicy="no-referrer"
              className="h-8 w-auto object-contain"
            />
          </div>
          <span className="font-headline text-title-md pt-1">SAVIOR · STJ Electronics</span>
          <p className="font-body text-body-md text-inverse-on-surface/75">
            Defense-Grade Zero-Trust biometric hardware, SAVIOR Copilot for HRMS, and Trusight BI
            trusted across 30,000+ Indian sites.
          </p>
          <div
            className="flex flex-wrap items-center gap-2 pt-2"
            aria-label="Social and messaging channels"
          >
            <a
              href="https://wa.me/911165646000"
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex items-center gap-1 px-2.5 py-1 rounded bg-white/10 text-inverse-on-surface font-label text-label-sm hover:bg-primary transition-colors"
            >
              <span>WhatsApp</span>
            </a>
            <a
              href="https://t.me/saviorstj"
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex items-center gap-1 px-2.5 py-1 rounded bg-white/10 text-inverse-on-surface font-label text-label-sm hover:bg-primary transition-colors"
            >
              <span>Telegram</span>
            </a>
            <a
              href="https://www.facebook.com/saviorstj"
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex items-center gap-1 px-2.5 py-1 rounded bg-white/10 text-inverse-on-surface font-label text-label-sm hover:bg-primary transition-colors"
            >
              <span>Facebook</span>
            </a>
            <a
              href="https://www.youtube.com/@saviorstj"
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex items-center gap-1 px-2.5 py-1 rounded bg-white/10 text-inverse-on-surface font-label text-label-sm hover:bg-primary transition-colors"
            >
              <span>YouTube</span>
            </a>
          </div>
        </div>

        <div className="flex flex-col gap-2">
          <span className="font-label text-label-lg pb-1">Hardware Readers</span>
          <Link to="/readers-catalog" className="font-body text-body-md text-inverse-on-surface/75 hover:text-inverse-on-surface">
            FT2xx / FT3xx Face + Card
          </Link>
          <Link to="/readers-catalog" className="font-body text-body-md text-inverse-on-surface/75 hover:text-inverse-on-surface">
            88xx / 89xx Fingerprint
          </Link>
          <Link to="/readers-catalog" className="font-body text-body-md text-inverse-on-surface/75 hover:text-inverse-on-surface">
            78xx / 79xx Smart Card
          </Link>
          <Link to="/readers-catalog" className="font-body text-body-md text-inverse-on-surface/75 hover:text-inverse-on-surface">
            Industrial IP65 Terminals
          </Link>
        </div>

        <div className="flex flex-col gap-2">
          <span className="font-label text-label-lg pb-1">Platform &amp; Governance</span>
          <Link to="/ai-solutions-catalog" className="font-body text-body-md text-inverse-on-surface/75 hover:text-inverse-on-surface">
            AI &amp; ZTA Suite (SaaS / On-Prem)
          </Link>
          <Link to="/#future-roadmap" className="font-body text-body-md text-inverse-on-surface/75 hover:text-inverse-on-surface">
            Future Roadmap
          </Link>
          <Link to="/about-us#director-message" className="font-body text-body-md text-inverse-on-surface/75 hover:text-inverse-on-surface">
            Director&apos;s Message
          </Link>
          <Link to="/about-us#company-visit" className="font-body text-body-md text-inverse-on-surface/75 hover:text-inverse-on-surface">
            Schedule Company Visit
          </Link>
          <Link to="/about-us#company-policy" className="font-body text-body-md text-inverse-on-surface/75 hover:text-inverse-on-surface">
            Company Policies &amp; DPDP
          </Link>
          <Link to="/employee-zone" className="font-body text-body-md text-inverse-on-surface/75 hover:text-inverse-on-surface">
            Employee Zone (Media Hub)
          </Link>
          <Link to="/careers" className="font-body text-body-md text-inverse-on-surface/75 hover:text-inverse-on-surface">
            Careers
          </Link>
        </div>

        <div className="flex flex-col gap-2">
          <span className="font-label text-label-lg pb-1">Support &amp; Enquiries</span>
          <Link to="/support-sales-desk" className="font-body text-body-md text-inverse-on-surface/75 hover:text-inverse-on-surface">
            Support &amp; Sales Desk
          </Link>
          <Link to="/amc-support-portal" className="font-body text-body-md text-inverse-on-surface/75 hover:text-inverse-on-surface">
            AMC Support Portal
          </Link>
          <Link to="/contact-us" className="font-body text-body-md text-inverse-on-surface/75 hover:text-inverse-on-surface">
            Contact Us
          </Link>
          <button
            type="button"
            onClick={() => openAiDrawer('amc')}
            className="text-left font-body text-body-md text-inverse-on-surface/75 hover:text-inverse-on-surface"
          >
            SAVIOR AI AMC Desk
          </button>
          <span className="font-mono text-mono-sm text-inverse-primary pt-1">support@saviorstj.com</span>
        </div>
      </div>

      <div className="border-t border-white/10">
        <div className="max-w-7xl mx-auto px-page-margin py-4 flex flex-wrap items-center justify-between gap-4 font-mono text-mono-sm text-inverse-on-surface/65">
          <span>STJ Electronics Pvt. Ltd. · Est. 1984 · New Delhi</span>
          <span>ISO 9000 · ISO 27000 · CRISIL SE1A</span>
        </div>
      </div>
    </footer>
  );
}
