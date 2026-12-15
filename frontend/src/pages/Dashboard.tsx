import { useEffect, useState } from "react";
import { Link } from "react-router";
import { useApi } from "../api";
import { Banner, SeverityBadge, StatusLabel } from "../ui";
import { type Dashboard as DashboardData } from "../types";

/**
 * FR-RPT-01 / FR-RPT-04. Numbers come from GET /api/dashboard, which counts in
 * the database - this page never loads a finding, so it never holds one.
 */
export default function Dashboard() {
  const api = useApi();
  const [data, setData] = useState<DashboardData | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let current = true;
    void api<DashboardData>("GET", "/api/dashboard").then((r) => {
      if (!current) return;
      if (r.ok) setData(r.data);
      else setError(r.message);
    });
    return () => {
      current = false;
    };
  }, [api]);

  if (error) return <Banner tone="danger">{error}</Banner>;
  if (!data) return <p className="muted">Loading…</p>;

  // Bars share one scale per chart, so lengths can be compared within it.
  const maxSeverity = Math.max(1, ...data.bySeverity.map((s) => s.open));
  const maxStatus = Math.max(1, ...data.byStatus.map((s) => s.count));

  return (
    <section className="dashboard">
      <div className="page-head">
        <h1 className="page-title">Dashboard</h1>
        <span className="muted">as of {new Date(data.generatedAt).toLocaleString()}</span>
      </div>

      <div className="tiles">
        <Tile label="Open findings" value={data.open} />
        <Tile
          label="Overdue"
          value={data.overdue}
          // Colour is never the only signal: the "past due date" note says it too.
          tone={data.overdue > 0 ? "danger" : undefined}
          note={data.overdue > 0 ? "past due date" : "none past due"}
        />
        <Tile
          label="SLA compliance"
          value={data.slaCompliancePercent === null ? "—" : `${data.slaCompliancePercent}%`}
          note="of open findings with a due date, on time"
        />
        <Tile label="No due date" value={data.openWithoutDueDate} note="open, no SLA set yet" />
      </div>

      <h2 className="section-label">Open findings by severity</h2>
      <div className="bars">
        {data.bySeverity.map((s) => (
          <Link
            key={s.severity}
            to={`/findings?severity=${s.severity}`}
            className="bar-row"
            title={`${s.severity}: ${s.open} open, ${s.overdue} overdue`}
          >
            <span className="bar-label">
              <SeverityBadge severity={s.severity} />
            </span>
            <span className="bar-track">
              <span className="bar" style={{ width: `${(100 * s.open) / maxSeverity}%` }} />
            </span>
            <span className="bar-value">
              {s.open}
              {s.overdue > 0 && <span className="overdue"> · {s.overdue} overdue</span>}
            </span>
          </Link>
        ))}
      </div>

      <h2 className="section-label">All findings by status</h2>
      <div className="bars">
        {data.byStatus.map((s) => (
          <Link
            key={s.status}
            to={`/findings?status=${s.status}`}
            className="bar-row"
            data-closed={!s.isOpen}
            title={`${s.status}: ${s.count} (${s.isOpen ? "open" : "closed"})`}
          >
            <span className="bar-label">
              <StatusLabel status={s.status} />
              {!s.isOpen && <span className="muted"> closed</span>}
            </span>
            <span className="bar-track">
              <span className="bar" style={{ width: `${(100 * s.count) / maxStatus}%` }} />
            </span>
            <span className="bar-value">{s.count}</span>
          </Link>
        ))}
      </div>
    </section>
  );
}

function Tile({
  label,
  value,
  note,
  tone,
}: {
  label: string;
  value: number | string;
  note?: string;
  tone?: "danger";
}) {
  return (
    <div className="tile" data-tone={tone}>
      <span className="tile-label">{label}</span>
      <span className="tile-value">{value}</span>
      {note && <span className="tile-note">{note}</span>}
    </div>
  );
}
