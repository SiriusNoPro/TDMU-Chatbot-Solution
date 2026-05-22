/* eslint-disable react-hooks/set-state-in-effect */
import React, { useEffect, useMemo, useState } from "react";
import { supportApi } from "../../../../../services/api";
import { supportGatewayApi } from "../../../../../services/adminGateway";
import { notifyError, notifyInfo, notifySuccess, notifyWarning } from "../../../../../utils/feedback";
import "../AdminWorkspace.css";

const normalize = (value) => String(value || "").trim().toLowerCase();
const EMPTY_FORM = { id: "", status: "OPEN", priority: "NORMAL", assignedUserName: "", internalNote: "", reply: "" };
const SearchIcon = () => (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
    <circle cx="11" cy="11" r="7" />
    <line x1="21" y1="21" x2="16.65" y2="16.65" />
  </svg>
);

function AdminTicketsConnected() {
  const [tickets, setTickets] = useState([]);
  const [categories, setCategories] = useState([]);
  const [status, setStatus] = useState("");
  const [search, setSearch] = useState("");
  const [selectedId, setSelectedId] = useState("");
  const [form, setForm] = useState(EMPTY_FORM);

  const loadData = async () => {
    try {
      const [ticketsR, categoriesR] = await Promise.allSettled([supportApi.tickets(), supportApi.categories()]);
      const mergedTickets = supportGatewayApi.mergeTickets(ticketsR.status === "fulfilled" ? ticketsR.value : []);
      setTickets(mergedTickets);
      setCategories(categoriesR.status === "fulfilled" && Array.isArray(categoriesR.value) ? categoriesR.value : []);
      setSelectedId((current) => current || mergedTickets[0]?.id || "");
      setStatus(ticketsR.status === "rejected" ? (ticketsR.reason?.message || "Không tải được ticket.") : "");
      notifyInfo(`Đã nạp ${mergedTickets.length} ticket hỗ trợ.`, "Tickets quản trị");
    } catch (error) {
      const message = error.message || "Không tải được tickets.";
      setStatus(message);
      notifyError(message, "Tải tickets thất bại");
    }
  };

  useEffect(() => { loadData(); }, []);

  const filteredTickets = useMemo(() => {
    const needle = normalize(search);
    return tickets.filter((item) => !needle || normalize(`${item.code} ${item.subject} ${item.description} ${item.status} ${item.priority}`).includes(needle));
  }, [search, tickets]);

  const selectedTicket = useMemo(() => filteredTickets.find((item) => String(item.id) === String(selectedId)) || tickets.find((item) => String(item.id) === String(selectedId)) || null, [filteredTickets, tickets, selectedId]);

  useEffect(() => {
    if (!selectedTicket) {
      setForm(EMPTY_FORM);
      return;
    }
    setForm({
      id: selectedTicket.id,
      status: selectedTicket.status || "OPEN",
      priority: selectedTicket.priority || "NORMAL",
      assignedUserName: selectedTicket.assignedUserName || selectedTicket.assignedToName || "",
      internalNote: selectedTicket.internalNote || "",
      reply: "",
    });
  }, [selectedTicket]);

  const saveWorkflow = async () => {
    if (!form.id) {
      notifyWarning("Hãy chọn ticket để cập nhật workflow.", "Chưa chọn ticket");
      return;
    }
    try {
      const updated = await supportGatewayApi.saveTicketWorkflow(form);
      setTickets((current) => current.map((item) => (String(item.id) === String(updated.id) ? { ...item, ...updated, status: form.status, priority: form.priority, assignedUserName: form.assignedUserName } : item)));
      setForm((current) => ({ ...current, reply: "", internalNote: "" }));
      notifySuccess("Đã cập nhật ticket và ghi phản hồi nội bộ.", "Cập nhật ticket thành công");
    } catch (error) {
      notifyError(error.message || "Không cập nhật được ticket.", "Cập nhật ticket thất bại");
    }
  };

  const openCount = useMemo(() => tickets.filter((item) => ["OPEN", "IN_PROGRESS", "PENDING"].includes(String(item.status || "").toUpperCase())).length, [tickets]);
  const urgentCount = useMemo(() => tickets.filter((item) => String(item.priority || "").toUpperCase() === "URGENT").length, [tickets]);
  const resolvedCount = useMemo(() => tickets.filter((item) => ["RESOLVED", "CLOSED"].includes(String(item.status || "").toUpperCase())).length, [tickets]);

  return (
    <div className="admin-workspace">
      <section className="admin-workspace__hero">
        <div className="admin-workspace__heading">
          <div className="admin-workspace__eyebrow">Support Desk</div>
          <h1 className="admin-workspace__title">Tickets hỗ trợ</h1>
          <p className="admin-workspace__subtitle">Danh sách ticket được tái bố cục để ưu tiên việc xử lý nhanh: danh sách trái, chi tiết phải và workflow cập nhật ở dưới.</p>
        </div>
        <div className="admin-workspace__actions">
          <button className="admin-btn admin-btn--ghost" type="button" onClick={loadData}>Đồng bộ lại</button>
        </div>
      </section>

      <section className="admin-toolbar">
        <div className="admin-toolbar__left">
          <div className="admin-search-wrap">
            <SearchIcon />
            <input className="admin-search" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Tìm ticket, mã phiếu, nội dung..." />
          </div>
          <div className="admin-chip-group">
            <span className="admin-chip admin-chip--active">{filteredTickets.length} ticket</span>
            <span className="admin-chip">{categories.length} danh mục</span>
          </div>
        </div>
      </section>

      <section className="admin-stats">
        <div className="admin-stat"><div className="admin-stat__label">Tổng ticket</div><div className="admin-stat__value">{tickets.length}</div><div className="admin-stat__meta">Toàn bộ yêu cầu hỗ trợ</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Đang mở</div><div className="admin-stat__value">{openCount}</div><div className="admin-stat__meta">Cần tiếp tục xử lý</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Ưu tiên cao</div><div className="admin-stat__value">{urgentCount}</div><div className="admin-stat__meta">Ticket urgent cần chú ý</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Đã xử lý</div><div className="admin-stat__value">{resolvedCount}</div><div className="admin-stat__meta">Resolved hoặc closed</div></div>
      </section>

      {status && <div className="admin-alert">{status}</div>}

      <section className="admin-grid">
        <div className="admin-card">
          <div className="admin-card__header">
            <div>
              <h2 className="admin-card__title">Danh sách ticket</h2>
              <p className="admin-card__subtitle">Hiển thị theo tiêu đề, người gửi, trạng thái và mức ưu tiên để xử lý nhanh hơn.</p>
            </div>
          </div>
          <div className="admin-list-table">
            <div className="admin-list-table__head" style={{ gridTemplateColumns: "minmax(0,2.2fr) 130px 130px 120px" }}>
              <div>Ticket</div>
              <div>Trạng thái</div>
              <div>Ưu tiên</div>
              <div>Mã</div>
            </div>
            <div className="admin-list-table__body admin-table-scroll">
              {filteredTickets.map((item) => (
                <button
                  type="button"
                  key={item.id}
                  className={`admin-list-table__row ${String(selectedId) === String(item.id) ? "is-selected" : ""}`}
                  style={{ gridTemplateColumns: "minmax(0,2.2fr) 130px 130px 120px" }}
                  onClick={() => setSelectedId(item.id)}
                >
                  <div>
                    <div className="admin-row-title">{item.subject || item.code || item.id}</div>
                    <div className="admin-row-subtitle">{item.requesterName || item.createdByName || "Người gửi"} • {item.description || "Không có mô tả"}</div>
                  </div>
                  <div><span className="admin-pill admin-pill--blue">{item.status || "OPEN"}</span></div>
                  <div><span className={`admin-pill admin-pill--${String(item.priority || "").toUpperCase() === "URGENT" ? "red" : "orange"}`}>{item.priority || "NORMAL"}</span></div>
                  <div className="admin-muted">{item.code || item.id}</div>
                </button>
              ))}
              {!filteredTickets.length && <div className="admin-empty">Không có ticket phù hợp với bộ lọc hiện tại.</div>}
            </div>
          </div>
        </div>

        <div className="admin-detail">
          <div className="admin-card admin-card--pad admin-card--soft">
            <div className="admin-workspace__eyebrow">Ticket detail</div>
            <h2 className="admin-card__title" style={{ marginBottom: 8 }}>{selectedTicket?.subject || "Chưa chọn ticket"}</h2>
            <p className="admin-card__subtitle" style={{ marginTop: 0 }}>{selectedTicket?.description || "Chọn một ticket để xem nhanh nội dung và cập nhật workflow."}</p>
            <div className="admin-kv" style={{ marginTop: 16 }}>
              <div className="admin-kv__row"><span className="admin-kv__label">Mã ticket</span><span className="admin-kv__value">{selectedTicket?.code || "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Người gửi</span><span className="admin-kv__value">{selectedTicket?.requesterName || selectedTicket?.createdByName || "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Trạng thái</span><span className="admin-kv__value">{selectedTicket?.status || "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Ưu tiên</span><span className="admin-kv__value">{selectedTicket?.priority || "-"}</span></div>
            </div>
          </div>

          <div className="admin-card admin-card--pad">
            <h3 className="admin-card__title" style={{ marginBottom: 12 }}>Danh mục ticket</h3>
            <div className="admin-tag-cloud">
              {categories.map((item) => <span key={item.id || item.code} className="admin-pill admin-pill--gray">{item.name || item.code}</span>)}
              {!categories.length && <div className="admin-empty" style={{ paddingInline: 0 }}>Chưa có danh mục hỗ trợ.</div>}
            </div>
          </div>
        </div>
      </section>

      <section className="admin-card admin-card--pad" style={{ marginTop: 18 }}>
        <div style={{ display: "flex", justifyContent: "space-between", gap: 12, alignItems: "flex-start", marginBottom: 18, flexWrap: "wrap" }}>
          <div>
            <h2 className="admin-card__title">Workflow ticket</h2>
            <p className="admin-card__subtitle">Cập nhật trạng thái, ưu tiên, ghi chú nội bộ và phản hồi trực tiếp từ một khu tác nghiệp duy nhất.</p>
          </div>
          <span className="admin-chip">{supportGatewayApi.routeMap.tickets}</span>
        </div>

        <div className="admin-form-grid admin-form-grid--4">
          <div className="admin-field"><label>Trạng thái</label><select className="admin-select" value={form.status} onChange={(event) => setForm((current) => ({ ...current, status: event.target.value }))}><option value="OPEN">OPEN</option><option value="IN_PROGRESS">IN_PROGRESS</option><option value="PENDING">PENDING</option><option value="RESOLVED">RESOLVED</option><option value="CLOSED">CLOSED</option></select></div>
          <div className="admin-field"><label>Ưu tiên</label><select className="admin-select" value={form.priority} onChange={(event) => setForm((current) => ({ ...current, priority: event.target.value }))}><option value="LOW">LOW</option><option value="NORMAL">NORMAL</option><option value="HIGH">HIGH</option><option value="URGENT">URGENT</option></select></div>
          <div className="admin-field"><label>Người xử lý</label><input className="admin-input" value={form.assignedUserName} onChange={(event) => setForm((current) => ({ ...current, assignedUserName: event.target.value }))} placeholder="Tên admin / nhân viên" /></div>
        </div>
        <div className="admin-form-grid admin-form-grid--2" style={{ marginTop: 16 }}>
          <div className="admin-field"><label>Ghi chú nội bộ</label><textarea className="admin-textarea" value={form.internalNote} onChange={(event) => setForm((current) => ({ ...current, internalNote: event.target.value }))} /></div>
          <div className="admin-field"><label>Phản hồi tới người dùng</label><textarea className="admin-textarea" value={form.reply} onChange={(event) => setForm((current) => ({ ...current, reply: event.target.value }))} /></div>
        </div>
        <div className="admin-actions-bar">
          <div className="admin-actions-bar__left"><button type="button" className="admin-btn admin-btn--ghost" onClick={() => setForm((current) => ({ ...current, internalNote: "", reply: "" }))}>Xóa nội dung nhập</button></div>
          <div className="admin-actions-bar__right"><button type="button" className="admin-btn admin-btn--primary" onClick={saveWorkflow}>Cập nhật ticket</button></div>
        </div>
      </section>
    </div>
  );
}

export default AdminTicketsConnected;
