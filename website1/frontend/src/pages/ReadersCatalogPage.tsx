import { IMAGES, ZTA_SECURITY_PILLARS } from '../data/saviorData';
import { useSavior } from '../context/SaviorContext';
import { ResilientImage } from '../components/ResilientImage';

export function ReadersCatalogPage() {
  const { quickAskAi } = useSavior();

  return (
    <>
      {/* Hardware Hero Header */}
      <section className="bg-inverse-surface text-inverse-on-surface border-b border-outline-variant/25 py-gutter-xl">
        <div className="max-w-7xl mx-auto px-page-margin flex flex-col gap-gutter-md">
          <span className="font-mono text-mono-sm text-secondary uppercase tracking-wider">
            100% STJ IN-HOUSE · IOT-ENABLED · NIST 805 QUALIFIED (ZTA) · TLS 1.2/1.3 + PQC
          </span>
          <h1 className="font-headline text-display-lg-mobile md:text-display-lg text-inverse-on-surface text-balance max-w-4xl">
            IoT-Enabled, DPDP &amp; NIST 805 (ZTA) Biometric Readers
          </h1>
          <p className="font-body text-body-lg text-inverse-on-surface/75 max-w-prose text-pretty">
            Engineered and manufactured solely by STJ Electronics (no third-party OEMs). All STJ
            readers—FT2xx/FT3xx Face, 88xx/89xx Fingerprint, 78xx/79xx Smart Card, and SAVIOR
            Industrial (MB/MX)—are IoT-enabled, IoT-compliant, and NIST 805 Standard Qualified
            using Zero-Trust Architecture (ZTA) in LAN / LAN + Wi-Fi variants.
          </p>
        </div>
      </section>

      {/* Readers Showcase Grid */}
      <section
        id="readers-grid"
        className="max-w-7xl mx-auto px-page-margin py-section flex flex-col gap-gutter-xl"
      >
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-gutter-lg items-stretch">
          <article className="h-full bg-surface-container-lowest border border-outline-variant rounded-lg p-gutter-lg flex flex-col gap-gutter-md hover:border-primary/50 transition-colors">
            <ResilientImage
              src={IMAGES.readerFaceSmartcard}
              alt="SAVIOR FT2xx and FT3xx Face Recognition and Smart Card Reader"
              fallbackTitle="FT2xx / FT3xx Series"
              className="w-full aspect-[4/3] object-cover object-right rounded-md border border-outline-variant"
            />
            <header className="flex flex-col gap-1">
              <span className="font-mono text-mono-sm text-primary">FT2XX / FT3XX SERIES</span>
              <h2 className="font-headline text-title-lg text-on-surface">
                Face + Smart Card Reader
              </h2>
            </header>
            <div className="flex-1 flex flex-col gap-gutter-sm">
              <p className="font-body text-body-md text-on-surface-variant">
                Fully DPDP-compliant dual-camera AI liveness face detection paired with contactless
                RFID smart card verification.
              </p>
              <dl className="flex flex-col gap-1 font-mono text-mono-sm text-on-surface-variant tabular-nums pt-gutter-xs border-t border-outline-variant">
                <div className="flex justify-between">
                  <dt>Compliance</dt>
                  <dd className="text-on-surface">IoT · NIST 805 (ZTA) · DPDP</dd>
                </div>
                <div className="flex justify-between">
                  <dt>Security</dt>
                  <dd className="text-on-surface">HW Root + mTLS + PQC</dd>
                </div>
                <div className="flex justify-between">
                  <dt>Network</dt>
                  <dd className="text-on-surface">LAN / LAN + Wi-Fi</dd>
                </div>
              </dl>
            </div>
            <footer className="pt-gutter-sm border-t border-outline-variant flex items-center justify-between">
              <button
                type="button"
                onClick={() =>
                  void quickAskAi(
                    'Request datasheet and LAN vs LAN + Wi-Fi specs for FT2xx / FT3xx Face + Smart Card Readers',
                    'recommend'
                  )
                }
                className="font-label text-label-md text-primary hover:underline"
              >
                Ask AI for Datasheet
              </button>
              <span className="material-symbols-outlined text-primary text-title-md" aria-hidden="true">
                arrow_forward
              </span>
            </footer>
          </article>

          <article className="h-full bg-surface-container-lowest border border-outline-variant rounded-lg p-gutter-lg flex flex-col gap-gutter-md hover:border-primary/50 transition-colors">
            <ResilientImage
              src={IMAGES.readerFingerprint}
              alt="SAVIOR 88xx and 89xx Fingerprint and Smart Card Reader"
              fallbackTitle="88xx / 89xx Series"
              className="w-full aspect-[4/3] object-cover object-left rounded-md border border-outline-variant"
            />
            <header className="flex flex-col gap-1">
              <span className="font-mono text-mono-sm text-primary">88XX / 89XX SERIES</span>
              <h2 className="font-headline text-title-lg text-on-surface">
                Smart Card + Fingerprint
              </h2>
            </header>
            <div className="flex-1 flex flex-col gap-gutter-sm">
              <p className="font-body text-body-md text-on-surface-variant">
                Fully DPDP-compliant fingerprint verification with 1:1 Smart Card templates, hardware
                root of trust, and mTLS transport.
              </p>
              <dl className="flex flex-col gap-1 font-mono text-mono-sm text-on-surface-variant tabular-nums pt-gutter-xs border-t border-outline-variant">
                <div className="flex justify-between">
                  <dt>Compliance</dt>
                  <dd className="text-on-surface">IoT · NIST 805 (ZTA) · DPDP</dd>
                </div>
                <div className="flex justify-between">
                  <dt>Security</dt>
                  <dd className="text-on-surface">HW Root + mTLS + PQC</dd>
                </div>
                <div className="flex justify-between">
                  <dt>Network</dt>
                  <dd className="text-on-surface">LAN / LAN + Wi-Fi</dd>
                </div>
              </dl>
            </div>
            <footer className="pt-gutter-sm border-t border-outline-variant flex items-center justify-between">
              <button
                type="button"
                onClick={() =>
                  void quickAskAi(
                    'Compare 88xx and 89xx Series DPDP-compliant Fingerprint hardware specs (LAN and LAN + Wi-Fi)',
                    'recommend'
                  )
                }
                className="font-label text-label-md text-primary hover:underline"
              >
                Ask AI for Datasheet
              </button>
              <span className="material-symbols-outlined text-primary text-title-md" aria-hidden="true">
                arrow_forward
              </span>
            </footer>
          </article>

          <article className="h-full bg-surface-container-lowest border border-outline-variant rounded-lg p-gutter-lg flex flex-col gap-gutter-md hover:border-primary/50 transition-colors">
            <ResilientImage
              src={IMAGES.readerSmartCard7xxx}
              alt="SAVIOR 78xx and 79xx Smart Card Access and Attendance Reader"
              fallbackTitle="78xx / 79xx Series"
              className="w-full aspect-[4/3] object-cover object-left rounded-md border border-outline-variant"
            />
            <header className="flex flex-col gap-1">
              <span className="font-mono text-mono-sm text-primary">78XX / 79XX SERIES</span>
              <h2 className="font-headline text-title-lg text-on-surface">
                DPDP Smart Card Series
              </h2>
            </header>
            <div className="flex-1 flex flex-col gap-gutter-sm">
              <p className="font-body text-body-md text-on-surface-variant">
                Fully DPDP-compliant 13.56 MHz Mifare/DESFire smart card readers for campus doors,
                turnstiles, and enterprise fleets.
              </p>
              <dl className="flex flex-col gap-1 font-mono text-mono-sm text-on-surface-variant tabular-nums pt-gutter-xs border-t border-outline-variant">
                <div className="flex justify-between">
                  <dt>Compliance</dt>
                  <dd className="text-on-surface">IoT · NIST 805 (ZTA) · DPDP</dd>
                </div>
                <div className="flex justify-between">
                  <dt>Security</dt>
                  <dd className="text-on-surface">HW Root + mTLS + PQC</dd>
                </div>
                <div className="flex justify-between">
                  <dt>Network</dt>
                  <dd className="text-on-surface">LAN / LAN + Wi-Fi</dd>
                </div>
              </dl>
            </div>
            <footer className="pt-gutter-sm border-t border-outline-variant flex items-center justify-between">
              <button
                type="button"
                onClick={() =>
                  void quickAskAi(
                    'Tell me specs for 78xx / 79xx DPDP-compliant Smart Card Readers (LAN & Wi-Fi)',
                    'recommend'
                  )
                }
                className="font-label text-label-md text-primary hover:underline"
              >
                Ask AI for Datasheet
              </button>
              <span className="material-symbols-outlined text-primary text-title-md" aria-hidden="true">
                arrow_forward
              </span>
            </footer>
          </article>

          <article className="h-full bg-surface-container-lowest border border-outline-variant rounded-lg p-gutter-lg flex flex-col gap-gutter-md hover:border-primary/50 transition-colors">
            <ResilientImage
              src={IMAGES.readerIndustrialGate}
              alt="SAVIOR Industrial Reader (MB / MX Series) from saviorstj.com"
              fallbackTitle="SAVIOR Industrial Reader"
              className="w-full aspect-[4/3] object-cover object-left rounded-md border border-outline-variant"
            />
            <header className="flex flex-col gap-1">
              <span className="font-mono text-mono-sm text-tertiary">MB / MX INDUSTRIAL · IP65</span>
              <h2 className="font-headline text-title-lg text-on-surface">
                SAVIOR Industrial Reader
              </h2>
            </header>
            <div className="flex-1 flex flex-col gap-gutter-sm">
              <p className="font-body text-body-md text-on-surface-variant">
                Rugged metallic IP65 enclosure (500–10,000 users) with internal battery backup,
                bilingual audio prompts, and factory/mine turnstile readiness.
              </p>
              <dl className="flex flex-col gap-1 font-mono text-mono-sm text-on-surface-variant tabular-nums pt-gutter-xs border-t border-outline-variant">
                <div className="flex justify-between">
                  <dt>Compliance</dt>
                  <dd className="text-on-surface">IoT · NIST 805 (ZTA) · DPDP</dd>
                </div>
                <div className="flex justify-between">
                  <dt>Security</dt>
                  <dd className="text-on-surface">HW Root + mTLS + PQC</dd>
                </div>
                <div className="flex justify-between">
                  <dt>Network</dt>
                  <dd className="text-on-surface">LAN / LAN + Wi-Fi</dd>
                </div>
              </dl>
            </div>
            <footer className="pt-gutter-sm border-t border-outline-variant flex items-center justify-between">
              <button
                type="button"
                onClick={() =>
                  void quickAskAi(
                    'Tell me specs for SAVIOR Industrial Reader (MB / MX Series) supporting LAN / LAN + Wi-Fi, DPDP, and ZTA',
                    'recommend'
                  )
                }
                className="font-label text-label-md text-primary hover:underline"
              >
                Ask AI for Datasheet
              </button>
              <span className="material-symbols-outlined text-primary text-title-md" aria-hidden="true">
                arrow_forward
              </span>
            </footer>
          </article>
        </div>

        {/* Defense-Grade Zero-Trust Hardware Security Strip */}
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-gutter-md items-stretch">
          {ZTA_SECURITY_PILLARS.map((pillar) => (
            <article
              key={pillar.title}
              className="h-full bg-surface-container-low border border-outline-variant rounded-lg p-gutter-lg flex flex-col gap-gutter-xs"
            >
              <div className="flex items-center justify-between">
                <span className="font-mono text-mono-sm text-primary">{pillar.code}</span>
                <span className="material-symbols-outlined text-primary text-title-md" aria-hidden="true">
                  {pillar.icon}
                </span>
              </div>
              <h3 className="font-headline text-title-md text-on-surface">{pillar.title}</h3>
              <p className="font-body text-body-md text-on-surface-variant">{pillar.detail}</p>
            </article>
          ))}
        </div>

        {/* Technical Comparison Table */}
        <div className="bg-surface-container-lowest border border-outline-variant rounded-lg overflow-hidden">
          <div className="px-gutter-lg py-gutter-md border-b border-outline-variant bg-surface-container-low flex items-center justify-between">
            <h2 className="font-headline text-headline-sm text-on-surface">
              Hardware Specification &amp; Zero-Trust Matrix
            </h2>
            <span className="font-mono text-mono-sm text-primary">
              100% STJ IN-HOUSE · IOT · NIST 805 (ZTA) · DPDP + PQC
            </span>
          </div>
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse">
              <thead>
                <tr className="border-b border-outline-variant bg-surface-container-low">
                  <th className="px-gutter-lg py-gutter-md font-label text-label-md text-on-surface">
                    Series / Model
                  </th>
                  <th className="px-gutter-lg py-gutter-md font-label text-label-md text-on-surface">
                    Verification Mode
                  </th>
                  <th className="px-gutter-lg py-gutter-md font-label text-label-md text-on-surface">
                    Connectivity &amp; Security
                  </th>
                  <th className="px-gutter-lg py-gutter-md font-label text-label-md text-on-surface">
                    IoT &amp; Compliance
                  </th>
                </tr>
              </thead>
              <tbody className="divide-y divide-outline-variant">
                <tr>
                  <td className="px-gutter-lg py-gutter-md font-mono text-mono-md text-primary">
                    FT2xx / FT3xx Series
                  </td>
                  <td className="px-gutter-lg py-gutter-md font-body text-body-md text-on-surface">
                    Face 1:N + Smart Card
                  </td>
                  <td className="px-gutter-lg py-gutter-md font-body text-body-md text-on-surface-variant">
                    LAN / LAN + Wi-Fi · TLS 1.2/1.3 mTLS · HW Root
                  </td>
                  <td className="px-gutter-lg py-gutter-md font-mono text-mono-sm text-on-surface-variant tabular-nums">
                    IoT · NIST 805 (ZTA) · DPDP · PQC
                  </td>
                </tr>
                <tr>
                  <td className="px-gutter-lg py-gutter-md font-mono text-mono-md text-primary">
                    88xx / 89xx Series
                  </td>
                  <td className="px-gutter-lg py-gutter-md font-body text-body-md text-on-surface">
                    1:1 Card + 1:N Finger
                  </td>
                  <td className="px-gutter-lg py-gutter-md font-body text-body-md text-on-surface-variant">
                    LAN / LAN + Wi-Fi · TLS 1.2/1.3 mTLS · HW Root
                  </td>
                  <td className="px-gutter-lg py-gutter-md font-mono text-mono-sm text-on-surface-variant tabular-nums">
                    IoT · NIST 805 (ZTA) · DPDP · PQC
                  </td>
                </tr>
                <tr>
                  <td className="px-gutter-lg py-gutter-md font-mono text-mono-md text-primary">
                    78xx / 79xx Series
                  </td>
                  <td className="px-gutter-lg py-gutter-md font-body text-body-md text-on-surface">
                    Mifare / DESFire Card
                  </td>
                  <td className="px-gutter-lg py-gutter-md font-body text-body-md text-on-surface-variant">
                    LAN / LAN + Wi-Fi · TLS 1.2/1.3 mTLS · HW Root
                  </td>
                  <td className="px-gutter-lg py-gutter-md font-mono text-mono-sm text-on-surface-variant tabular-nums">
                    IoT · NIST 805 (ZTA) · DPDP · PQC
                  </td>
                </tr>
                <tr>
                  <td className="px-gutter-lg py-gutter-md font-mono text-mono-md text-primary">
                    Industrial Reader (MB / MX)
                  </td>
                  <td className="px-gutter-lg py-gutter-md font-body text-body-md text-on-surface">
                    Card + Biometric + Battery Backup
                  </td>
                  <td className="px-gutter-lg py-gutter-md font-body text-body-md text-on-surface-variant">
                    LAN / LAN + Wi-Fi · TLS 1.2/1.3 mTLS · HW Root
                  </td>
                  <td className="px-gutter-lg py-gutter-md font-mono text-mono-sm text-on-surface-variant tabular-nums">
                    IoT · NIST 805 (ZTA) · DPDP · IP65
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      </section>
    </>
  );
}
