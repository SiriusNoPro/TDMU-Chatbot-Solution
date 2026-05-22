/* eslint-disable react-hooks/set-state-in-effect */
import React, { useEffect, useMemo, useState } from "react";
import { supportApi } from "../../../../../services/api";
import { supportGatewayApi } from "../../../../../services/adminGateway";
import { notifyError, notifyInfo, notifySuccess, notifyWarning } from "../../../../../utils/feedback";
import "../AdminWorkspace.css";

const EMPTY_FORM = { id: "", status: "OPEN", priority: "NORMAL", adminResponse: "", internalNote: "" };
const normalize = (value) => String(value || "").trim().toLowerCase();
const SearchIcon = () => (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
    <circle cx="11" cy="11" r="7" />
    <line x1="21" y1="21" x2="16.65" y2="16.65" />
  </svg>
);

function AdminFeedbackConnected() {
  const [feedbacks, setFeedbacks] = useState([]);
  const [status, setStatus] = useState("");
  const [search, setSearch] = useState("");
  const [selectedId, setSelectedId] = useState("");
  const [form, setForm] = useState(EMPTY_FORM);

  const loadData = async () => {
    try {
      const result = await supportApi.feedbacks();
      const merged = supportGatewayApi.mergeFeedbacks(Array.isArray(result) ? result : []);
      setFeedbacks(merged);
      setSelectedId((current) => current || merged[0]?.id || "");
      setStatus("");
      notifyInfo(`Đã nạp ${merged.length} phản hồi người dùng.`, "Feedback quản trị");
    } catch (error) {
      const message = error.message || "Không tải được feedbacks.";
      setStatus(message);
      notifyError(message, "Tải feedback thất bại");
    }
  };

  useEffect(() => { loadData(); }, []);

  const filtered = useMemo(() => {
    const needle = normalize(search);
    return feedbacks.filter((item) => !needle || normalize(`${item.subject} ${item.content} ${item.status} ${item.priority}`).includes(needle));
  }, [feedbacks, search]);

  const selected = useMemo(() => filtered.find((item) => String(item.id) === String(selectedId)) || feedbacks.find((item) => String(item.id) === String(selectedId)) || null, [feedbacks, filtered, selectedId]);

  useEffect(() => {
    if (!selected) {
      setForm(EMPTY_FORM);
      return;
    }
    setForm({
      id: selected.id,
      status: selected.status || "OPEN",
      priority: selected.priority || "NORMAL",
      adminResponse: selected.adminResponse || "",
      internalNote: selected.internalNote || "",
    });
  }, [selected]);

  const saveWorkflow = async () => {
    if (!form.id) {
      notifyWarning("Hãy chọn feedback để xử lý.", "Chưa chọn feedback");
      return;
    }
    try {
      const updated = await supportGatewayApi.saveFeedbackWorkflow(form);
      setFeedbacks((current) => current.map((item) => (String(item.id) === String(updated.id) ? { ...item, ...updated, status: form.status, priority: form.priority, adminResponse: form.adminResponse, internalNote: form.internalNote } : item)));
      notifySuccess("Đã cập nhật phản hồi người dùng.", "Feedback đã được xử lý");
    } catch (error) {
      notifyError(error.message || "Không cập nhật được feedback.", "Cập nhật feedback thất bại");
    }
  };

  const openCount = useMemo(() => feedbacks.filter((item) => ["OPEN", "PENDING", "IN_PROGRESS"].includes(String(item.status || "").toUpperCase())).length, [feedbacks]);
  const negativeCount = useMemo(() => feedbacks.filter((item) => String(item.sentiment || item.priority || "").toUpperCase().includes("NEG") || String(item.priority || "").toUpperCase() === "HIGH").length, [feedbacks]);

  return (
    <div className="admin-workspace">
      <section className="admin-workspace__hero">
        <div className="admin-workspace__heading">
          <div className="admin-workspace__eyebrow">Voice of User</div>
          <h1 className="admin-workspace__title">Feedback người dùng</h1>
          <p className="admin-workspace__subtitle">Màn feedback được làm lại để phản hồi của người dùng không còn rời rạc: danh sách trái, phân tích nhanh phải và khu phản hồi rõ ràng ở bên dưới.</p>
        </div>
        <div className="admin-workspace__actions">
          <button className="admin-btn admin-btn--ghost" type="button" onClick={loadData}>Đồng bộ lại</button>
        </div>
      </section>

      <section className="admin-toolbar">
        <div className="admin-toolbar__left">
          <div className="admin-search-wrap">
            <SearchIcon />
            <input className="admin-search" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Tìm feedback, nội dung, mức ưu tiên..." />
          </div>
          <div className="admin-chip-group">
            <span className="admin-chip admin-chip--active">{filtered.length} feedback</span>
          </div>
        </div>
      </section>

      <section className="admin-stats">
        <div className="admin-stat"><div className="admin-stat__label">Tổng feedback</div><div className="admin-stat__value">{feedbacks.length}</div><div className="admin-stat__meta">Mọi phản hồi đã nhận</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Đang mở</div><div className="admin-stat__value">{openCount}</div><div className="admin-stat__meta">Cần phản hồi từ admin</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Nhạy cảm</div><div className="admin-stat__value">{negativeCount}</div><div className="admin-stat__meta">Ưu tiên rà soát sớm</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Đang chọn</div><div className="admin-stat__value">{selected ? 1 : 0}</div><div className="admin-stat__meta">Bản ghi sẵn sàng xử lý</div></div>
      </section>

      {status && <div className="admin-alert">{status}</div>}

      <section className="admin-grid">
        <div className="admin-card">
          <div className="admin-card__header">
            <div>
              <h2 className="admin-card__title">Danh sách feedback</h2>
              <p className="admin-card__subtitle">Ưu tiên hiển thị rõ chủ đề, người gửi và mức ưu tiên để phản hồi nhanh hơn.</p>
            </div>
          </div>
          <div className="admin-list-table">
            <div className="admin-list-table__head" style={{ gridTemplateColumns: "minmax(0,2.1fr) 130px 120px 120px" }}>
              <div>Feedback</div>
              <div>Trạng thái</div>
              <div>Ưu tiên</div>
              <div>Điểm</div>
            </div>
            <div className="admin-list-table__body admin-table-scroll">
              {filtered.map((item) => (
                <button
                  type="button"
                  key={item.id}
                  className={`admin-list-table__row ${String(selectedId) === String(item.id) ? "is-selected" : ""}`}
                  style={{ gridTemplateColumns: "minmax(0,2.1fr) 130px 120px 120px" }}
                  onClick={() => setSelectedId(item.id)}
                >
                  <div>
                    <div className="admin-row-title">{item.subject || item.categoryName || `Feedback #${item.id}`}</div>
                    <div className="admin-row-subtitle">{item.content || item.comment || "Không có nội dung chi tiết"}</div>
                  </div>
                  <div><span className="admin-pill admin-pill--blue">{item.status || "OPEN"}</span></div>
                  <div><span className={`admin-pill admin-pill--${String(item.priority || "").toUpperCase() === "HIGH" ? "red" : "purple"}`}>{item.priority || "NORMAL"}</span></div>
                  <div className="admin-muted">{item.score ?? item.rating ?? "-"}</div>
                </button>
              ))}
              {!filtered.length && <div className="admin-empty">Không có feedback phù hợp với từ khóa tìm kiếm.</div>}
            </div>
          </div>
        </div>

        <div className="admin-detail">
          <div className="admin-card admin-card--pad admin-card--soft">
            <div className="admin-workspace__eyebrow">Feedback detail</div>
            <h2 className="admin-card__title" style={{ marginBottom: 8 }}>{selected?.subject || selected?.categoryName || "Chưa chọn feedback"}</h2>
            <p className="admin-card__subtitle" style={{ marginTop: 0 }}>{selected?.content || selected?.comment || "Chọn một phản hồi để đọc nội dung và đưa ra phản hồi admin."}</p>
            <div className="admin-kv" style={{ marginTop: 16 }}>
              <div className="admin-kv__row"><span className="admin-kv__label">Trạng thái</span><span className="admin-kv__value">{selected?.status || "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Ưu tiên</span><span className="admin-kv__value">{selected?.priority || "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Điểm</span><span className="admin-kv__value">{selected?.score ?? selected?.rating ?? "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Người gửi</span><span className="admin-kv__value">{selected?.createdByName || selected?.email || "-"}</span></div>
            </div>
          </div>
        </div>
      </section>

      <section className="admin-card admin-card--pad" style={{ marginTop: 18 }}>
        <div style={{ display: "flex", justifyContent: "space-between", gap: 12, alignItems: "flex-start", marginBottom: 18, flexWrap: "wrap" }}>
          <div>
            <h2 className="admin-card__title">Xử lý feedback</h2>
            <p className="admin-card__subtitle">Tập trung trạng thái, ưu tiên, ghi chú nội bộ và phản hồi trả ra cho người dùng trong một khu thao tác duy nhất.</p>
          </div>
          <span className="admin-chip">{supportGatewayApi.routeMap.feedbacks}</span>
        </div>

        <div className="admin-form-grid admin-form-grid--4">
          <div className="admin-field"><label>Trạng thái</label><select className="admin-select" value={form.status} onChange={(event) => setForm((current) => ({ ...current, status: event.target.value }))}><option value="OPEN">OPEN</option><option value="IN_PROGRESS">IN_PROGRESS</option><option value="PENDING">PENDING</option><option value="RESOLVED">RESOLVED</option><option value="CLOSED">CLOSED</option></select></div>
          <div className="admin-field"><label>Ưu tiên</label><select className="admin-select" value={form.priority} onChange={(event) => setForm((current) => ({ ...current, priority: event.target.value }))}><option value="LOW">LOW</option><option value="NORMAL">NORMAL</option><option value="HIGH">HIGH</option></select></div>
        </div>
        <div className="admin-form-grid admin-form-grid--2" style={{ marginTop: 16 }}>
          <div className="admin-field"><label>Phản hồi admin</label><textarea className="admin-textarea" value={form.adminResponse} onChange={(event) => setForm((current) => ({ ...current, adminResponse: event.target.value }))} /></div>
          <div className="admin-field"><label>Ghi chú nội bộ</label><textarea className="admin-textarea" value={form.internalNote} onChange={(event) => setForm((current) => ({ ...current, internalNote: event.target.value }))} /></div>
        </div>
        <div className="admin-actions-bar">
          <div className="admin-actions-bar__left"><button type="button" className="admin-btn admin-btn--ghost" onClick={() => setForm((current) => ({ ...current, adminResponse: "", internalNote: "" }))}>Xóa nội dung nhập</button></div>
          <div className="admin-actions-bar__right"><button type="button" className="admin-btn admin-btn--primary" onClick={saveWorkflow}>Lưu xử lý</button></div>
        </div>
      </section>
    </div>
  );
}

export default AdminFeedbackConnected;
