/* eslint-disable react-hooks/set-state-in-effect, react-hooks/exhaustive-deps */
import React, { useEffect, useMemo, useState } from "react";
import { contentApi, mapApi, supportApi, identityApi } from "../../../../../services/api";
import { reportsGatewayApi } from "../../../../../services/adminGateway";
import { notifyError, notifyInfo, notifySuccess, notifyWarning } from "../../../../../utils/feedback";
import "../AdminWorkspace.css";

const FILTERS = { range: "30d", module: "all", role: "all" };
const SearchIcon = () => (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
    <circle cx="11" cy="11" r="7" />
    <line x1="21" y1="21" x2="16.65" y2="16.65" />
  </svg>
);

const buildFallbackRows = ({ pages = [], faqs = [], tickets = [], nodes = [], users = [] }) => ([
  { metric: "Content pages", value: pages.length, module: "content", note: "Tổng trang quản trị" },
  { metric: "FAQ entries", value: faqs.length, module: "content", note: "Kho tri thức" },
  { metric: "Support tickets", value: tickets.length, module: "support", note: "Yêu cầu hỗ trợ" },
  { metric: "Map nodes", value: nodes.length, module: "map", note: "Điểm bản đồ" },
  { metric: "Active users", value: users.filter((item) => item.active !== false).length, module: "identity", note: "Tài khoản đang hoạt động" },
]);

function AdminReports() {
  const [filters, setFilters] = useState(FILTERS);
  const [rows, setRows] = useState([]);
  const [status, setStatus] = useState("");
  const [search, setSearch] = useState("");

  const loadData = async (nextFilters = filters) => {
    try {
      const reportResult = await reportsGatewayApi.getReports(nextFilters);
      const nextRows = Array.isArray(reportResult?.rows) ? reportResult.rows : Array.isArray(reportResult) ? reportResult : [];
      setRows(nextRows);
      setStatus("");
      notifyInfo(`Đã nạp ${nextRows.length} dòng báo cáo.`, "Báo cáo quản trị");
    } catch (error) {
      const fallback = await Promise.allSettled([
        contentApi.pages(),
        contentApi.adminFaqs({}),
        supportApi.tickets(),
        mapApi.nodes(),
        identityApi.users(),
      ]);
      const [pagesR, faqsR, ticketsR, nodesR, usersR] = fallback;
      const nextRows = buildFallbackRows({
        pages: pagesR.status === "fulfilled" ? pagesR.value : [],
        faqs: faqsR.status === "fulfilled" ? faqsR.value : [],
        tickets: ticketsR.status === "fulfilled" ? ticketsR.value : [],
        nodes: nodesR.status === "fulfilled" ? nodesR.value : [],
        users: usersR.status === "fulfilled" ? usersR.value : [],
      });
      setRows(nextRows);
      setStatus(error.message || "Không tải được endpoint báo cáo, đang dùng dữ liệu tổng hợp tạm thời.");
      notifyWarning("Endpoint báo cáo chưa sẵn sàng, trang đang hiển thị báo cáo tổng hợp tạm thời.", "Fallback báo cáo");
    }
  };

  useEffect(() => { loadData(filters); }, []);

  const filteredRows = useMemo(() => rows.filter((item) => `${item.metric} ${item.module} ${item.note}`.toLowerCase().includes(search.toLowerCase())), [rows, search]);
  const totalValue = useMemo(() => filteredRows.reduce((sum, item) => sum + Number(item.value || 0), 0), [filteredRows]);

  const exportJson = async () => {
    try {
      await reportsGatewayApi.exportJson("tdmu-admin-report.json", filteredRows, filters);
      notifySuccess("Đã xuất JSON thành công.", "Xuất báo cáo");
    } catch (error) {
      notifyError(error.message || "Không xuất được JSON.", "Xuất JSON thất bại");
    }
  };

  const exportCsv = async () => {
    try {
      await reportsGatewayApi.exportCsv("tdmu-admin-report.csv", filteredRows, filters);
      notifySuccess("Đã xuất CSV thành công.", "Xuất báo cáo");
    } catch (error) {
      notifyError(error.message || "Không xuất được CSV.", "Xuất CSV thất bại");
    }
  };

  const exportPdf = async () => {
    try {
      await reportsGatewayApi.exportPdf("tdmu-admin-report.pdf", filteredRows, filters);
      notifySuccess("Đã yêu cầu xuất PDF.", "Xuất báo cáo");
    } catch (error) {
      notifyError(error.message || "Không xuất được PDF.", "Xuất PDF thất bại");
    }
  };

  return (
    <div className="admin-workspace">
      <section className="admin-workspace__hero">
        <div className="admin-workspace__heading">
          <div className="admin-workspace__eyebrow">Analytics</div>
          <h1 className="admin-workspace__title">Báo cáo & chỉ số</h1>
          <p className="admin-workspace__subtitle">Màn báo cáo được làm gọn theo kiểu điều hành: bộ lọc rõ ràng, bảng KPI dễ quét và các nút export nằm cùng một vùng thao tác.</p>
        </div>
        <div className="admin-workspace__actions">
          <button className="admin-btn admin-btn--ghost" type="button" onClick={() => loadData(filters)}>Làm mới báo cáo</button>
          <button className="admin-btn admin-btn--primary" type="button" onClick={exportCsv}>Xuất CSV</button>
        </div>
      </section>

      <section className="admin-toolbar">
        <div className="admin-toolbar__left">
          <div className="admin-search-wrap">
            <SearchIcon />
            <input className="admin-search" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Tìm metric, module, ghi chú..." />
          </div>
          <select className="admin-select" style={{ width: 140 }} value={filters.range} onChange={(event) => { const next = { ...filters, range: event.target.value }; setFilters(next); loadData(next); }}>
            <option value="7d">7 ngày</option>
            <option value="30d">30 ngày</option>
            <option value="90d">90 ngày</option>
            <option value="365d">1 năm</option>
          </select>
          <select className="admin-select" style={{ width: 150 }} value={filters.module} onChange={(event) => { const next = { ...filters, module: event.target.value }; setFilters(next); loadData(next); }}>
            <option value="all">Tất cả module</option>
            <option value="content">Content</option>
            <option value="map">Map</option>
            <option value="support">Support</option>
            <option value="identity">Identity</option>
          </select>
        </div>
        <div className="admin-toolbar__right">
          <button className="admin-btn admin-btn--ghost" type="button" onClick={exportJson}>JSON</button>
          <button className="admin-btn admin-btn--ghost" type="button" onClick={exportPdf}>PDF</button>
        </div>
      </section>

      <section className="admin-stats">
        <div className="admin-stat"><div className="admin-stat__label">Dòng báo cáo</div><div className="admin-stat__value">{filteredRows.length}</div><div className="admin-stat__meta">Kết quả sau khi lọc</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Tổng giá trị</div><div className="admin-stat__value">{totalValue}</div><div className="admin-stat__meta">Tổng cộng các metric số</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Khoảng thời gian</div><div className="admin-stat__value">{filters.range}</div><div className="admin-stat__meta">Phạm vi báo cáo đang xem</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Module</div><div className="admin-stat__value">{filters.module}</div><div className="admin-stat__meta">Phạm vi module hiện tại</div></div>
      </section>

      {status && <div className="admin-alert">{status}</div>}

      <section className="admin-card">
        <div className="admin-card__header">
          <div>
            <h2 className="admin-card__title">Bảng chỉ số tổng hợp</h2>
            <p className="admin-card__subtitle">Hiển thị các metric chính theo module để người quản trị có thể quét nhanh và xuất file ngay.</p>
          </div>
        </div>
        <div className="admin-list-table">
          <div className="admin-list-table__head" style={{ gridTemplateColumns: "minmax(0,2fr) 160px 140px minmax(0,1.8fr)" }}>
            <div>Metric</div>
            <div>Giá trị</div>
            <div>Module</div>
            <div>Ghi chú</div>
          </div>
          <div className="admin-list-table__body admin-table-scroll">
            {filteredRows.map((item, index) => (
              <div className="admin-list-table__row" key={`${item.metric}-${index}`} style={{ gridTemplateColumns: "minmax(0,2fr) 160px 140px minmax(0,1.8fr)", cursor: "default" }}>
                <div>
                  <div className="admin-row-title">{item.metric}</div>
                  {item.label ? <div className="admin-row-subtitle">{item.label}</div> : null}
                </div>
                <div><span className="admin-pill admin-pill--purple">{item.value}</span></div>
                <div className="admin-muted">{item.module || "general"}</div>
                <div className="admin-row-subtitle" style={{ marginTop: 0 }}>{item.note || "Không có ghi chú"}</div>
              </div>
            ))}
            {!filteredRows.length && <div className="admin-empty">Không có chỉ số nào phù hợp với bộ lọc hiện tại.</div>}
          </div>
        </div>
      </section>
    </div>
  );
}

export default AdminReports;
