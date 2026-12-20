export const ADMIN_PAGE_STYLES = `
  :host { display:block; color:#1d2b29; }
  .page-heading { display:flex; align-items:flex-start; justify-content:space-between; gap:1rem; margin-bottom:22px; }
  .page-heading h1 { margin:3px 0 7px; font-size:clamp(1.7rem,3vw,2.25rem); letter-spacing:-.055em; }
  .page-heading p,.muted { margin:0; color:#71807d; font-size:.9rem; line-height:1.55; }
  .eyebrow { margin:0; color:#39716a; font-size:.72rem; font-weight:800; letter-spacing:.13em; text-transform:uppercase; }
  .card { padding:20px; border:1px solid #e2e9e4; border-radius:16px; background:#fff; box-shadow:0 10px 24px rgb(34 61 53 / 3%); }
  .card + .card { margin-top:16px; }
  .section-heading { display:flex; align-items:flex-start; justify-content:space-between; gap:1rem; margin-bottom:15px; }
  .section-heading h2 { margin:0; font-size:1.05rem; letter-spacing:-.025em; }
  .section-heading p { margin:5px 0 0; color:#71807d; font-size:.84rem; line-height:1.5; }
  .grid { display:grid; grid-template-columns:repeat(2,minmax(0,1fr)); gap:14px; }
  .grid--three { grid-template-columns:repeat(3,minmax(0,1fr)); }
  .field { display:grid; gap:6px; min-width:0; }
  .field label,.field-label { color:#40514d; font-size:.78rem; font-weight:700; }
  .field input,.field select,.field textarea,.control { width:100%; min-height:43px; padding:10px 11px; border:1px solid #d6e0da; border-radius:9px; background:#fff; color:#1d2b29; font:inherit; font-size:.88rem; }
  .field textarea { min-height:86px; resize:vertical; }
  .field input:focus,.field select:focus,.field textarea:focus,.control:focus { outline:3px solid rgb(47 104 100 / 16%); border-color:#39716a; }
  .field input[type="checkbox"],input[type="checkbox"] { width:17px; min-height:17px; accent-color:#2f6864; }
  .actions { display:flex; flex-wrap:wrap; align-items:center; gap:9px; }
  .button { display:inline-flex; min-height:40px; align-items:center; justify-content:center; gap:7px; padding:0 13px; border:1px solid #d6e0da; border-radius:9px; background:#fff; color:#315a55; font:inherit; font-size:.82rem; font-weight:750; text-decoration:none; cursor:pointer; }
  .button:hover:not(:disabled) { background:#f2f7f4; }
  .button--primary { border-color:#2f6864; background:#2f6864; color:#fff; }
  .button--primary:hover:not(:disabled) { background:#245550; }
  .button--danger { color:#9b493f; }
  .button--small { min-height:32px; padding:0 9px; font-size:.75rem; }
  .button:disabled { opacity:.55; cursor:not-allowed; }
  .notice { margin:0 0 15px; }
  .error-text { color:#9b493f; font-size:.8rem; }
  .empty { padding:22px 10px; color:#71807d; font-size:.87rem; text-align:center; }
  .table-wrap { overflow-x:auto; }
  table { width:100%; border-collapse:collapse; text-align:left; }
  th,td { padding:12px 10px; border-bottom:1px solid #edf1ee; vertical-align:middle; }
  th { color:#71807d; font-size:.7rem; font-weight:800; letter-spacing:.08em; text-transform:uppercase; }
  td { color:#40514d; font-size:.82rem; }
  td strong { color:#1d2b29; }
  .badge { display:inline-flex; align-items:center; padding:4px 8px; border-radius:999px; background:#eff4f1; color:#52645f; font-size:.69rem; font-weight:750; white-space:nowrap; }
  .badge--active,.badge--scheduled { background:#e9f4ed; color:#2c6548; }
  .badge--cancelled,.badge--inactive { background:#f8eeec; color:#984c42; }
  .badge--completed { background:#eaf0f7; color:#426180; }
  .stat-grid { display:grid; grid-template-columns:repeat(3,minmax(0,1fr)); gap:13px; margin-bottom:16px; }
  .stat { padding:17px; border:1px solid #e2e9e4; border-radius:14px; background:#fff; }
  .stat span { display:block; color:#71807d; font-size:.75rem; }
  .stat strong { display:block; margin-top:8px; font-size:1.7rem; letter-spacing:-.05em; }
  .row { display:flex; align-items:center; justify-content:space-between; gap:12px; }
  .stack { display:grid; gap:14px; }
  .inline-list { display:flex; flex-wrap:wrap; align-items:center; gap:8px; }
  .divider { height:1px; margin:16px 0; border:0; background:#edf1ee; }
  @media(max-width:720px) { .grid,.grid--three,.stat-grid { grid-template-columns:1fr; } .page-heading { flex-direction:column; } .card { padding:16px; } }
`;
