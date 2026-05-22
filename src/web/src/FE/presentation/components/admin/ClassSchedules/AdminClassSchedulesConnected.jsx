/* eslint-disable react-hooks/set-state-in-effect */
import React, { useEffect, useMemo, useState } from "react";
import { scheduleApi } from "../../../../../services/api";
import { scheduleGatewayApi } from "../../../../../services/adminGateway";
import { notifyError, notifyInfo, notifySuccess, notifyWarning } from "../../../../../utils/feedback";
import "../AdminWorkspace.css";

const EMPTY_FORM = {
  id: "",
  semesterName: "",
  courseCode: "",
  courseName: "",
  sectionCode: "",
  roomIdFromMap: "",
  dayOfWeek: 1,
  startTime: "07:00",
  endTime: "09:00",
  startDate: "",
  endDate: "",
  note: "",
};

const normalize = (value) => String(value || "").trim().toLowerCase();
const scheduleDayOptions = [
  { value: 1, label: "Thứ 2" },
  { value: 2, label: "Thứ 3" },
  { value: 3, label: "Thứ 4" },
  { value: 4, label: "Thứ 5" },
  { value: 5, label: "Thứ 6" },
  { value: 6, label: "Thứ 7" },
  { value: 7, label: "CN" },
];
const SearchIcon = () => (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
    <circle cx="11" cy="11" r="7" />
    <line x1="21" y1="21" x2="16.65" y2="16.65" />
  </svg>
);
const getDayLabel = (dayOfWeek) => scheduleDayOptions.find((item) => item.value === Number(dayOfWeek))?.label || `Ngày ${dayOfWeek}`;

function AdminClassSchedulesConnected() {
  const [entries, setEntries] = useState([]);
  const [conflicts, setConflicts] = useState([]);
  const [semesters, setSemesters] = useState([]);
  const [status, setStatus] = useState("");
  const [search, setSearch] = useState("");
  const [selectedId, setSelectedId] = useState("");
  const [form, setForm] = useState(EMPTY_FORM);

  const loadData = async () => {
    try {
      const [entriesR, conflictsR, semestersR] = await Promise.allSettled([
        scheduleApi.entries(),
        scheduleApi.conflicts(),
        scheduleApi.semesters(),
      ]);

      const mergedEntries = scheduleGatewayApi.mergeEntries(entriesR.status === "fulfilled" ? entriesR.value : []);
      const mergedConflicts = conflictsR.status === "fulfilled" && Array.isArray(conflictsR.value) ? conflictsR.value : [];
      const mergedSemesters = semestersR.status === "fulfilled" && Array.isArray(semestersR.value) ? semestersR.value : [];

      setEntries(mergedEntries);
      setConflicts(mergedConflicts);
      setSemesters(mergedSemesters);
      setSelectedId((current) => current || mergedEntries[0]?.id || "");
      setStatus(entriesR.status === "rejected" ? (entriesR.reason?.message || "Không tải được lịch học.") : "");
      notifyInfo(`Đã nạp ${mergedEntries.length} buổi học và ${mergedConflicts.length} conflict.`, "Lịch học quản trị");
    } catch (error) {
      const message = error.message || "Không tải được lịch học.";
      setStatus(message);
      notifyError(message, "Tải lịch học thất bại");
    }
  };

  useEffect(() => { loadData(); }, []);

  const filteredEntries = useMemo(() => {
    const needle = normalize(search);
    return entries.filter((item) => !needle || normalize(`${item.sectionCode} ${item.courseCode} ${item.courseName} ${item.roomIdFromMap} ${item.semesterName}`).includes(needle));
  }, [entries, search]);

  const selectedEntry = useMemo(() => filteredEntries.find((item) => String(item.id) === String(selectedId)) || entries.find((item) => String(item.id) === String(selectedId)) || null, [entries, filteredEntries, selectedId]);

  useEffect(() => {
    if (!selectedEntry) {
      setForm(EMPTY_FORM);
      return;
    }
    setForm({
      id: selectedEntry.id || "",
      semesterName: selectedEntry.semesterName || "",
      courseCode: selectedEntry.courseCode || "",
      courseName: selectedEntry.courseName || "",
      sectionCode: selectedEntry.sectionCode || "",
      roomIdFromMap: selectedEntry.roomIdFromMap || "",
      dayOfWeek: selectedEntry.dayOfWeek || 1,
      startTime: selectedEntry.startTime || "07:00",
      endTime: selectedEntry.endTime || "09:00",
      startDate: selectedEntry.startDate ? String(selectedEntry.startDate).slice(0, 10) : "",
      endDate: selectedEntry.endDate ? String(selectedEntry.endDate).slice(0, 10) : "",
      note: selectedEntry.note || "",
    });
  }, [selectedEntry]);

  const saveEntry = async () => {
    if (!form.courseCode.trim() || !form.sectionCode.trim() || !form.semesterName.trim()) {
      notifyWarning("Vui lòng nhập học kỳ, mã học phần và mã lớp học phần.", "Thiếu dữ liệu lịch học");
      return;
    }
    try {
      const saved = await scheduleGatewayApi.saveEntry(form);
      setEntries((current) => {
        const index = current.findIndex((item) => String(item.id) === String(saved.id));
        if (index >= 0) {
          const next = [...current];
          next[index] = { ...current[index], ...saved };
          return next;
        }
        return [saved, ...current];
      });
      setSelectedId(saved.id);
      notifySuccess("Đã lưu buổi học vào hệ thống quản trị.", "Lưu lịch học thành công");
    } catch (error) {
      notifyError(error.message || "Không lưu được lịch học.", "Lưu lịch học thất bại");
    }
  };

  const deleteEntry = async () => {
    if (!form.id) {
      notifyWarning("Chưa chọn buổi học để xóa.", "Chưa chọn bản ghi");
      return;
    }
    try {
      await scheduleGatewayApi.deleteEntry(form.id);
      setEntries((current) => current.filter((item) => String(item.id) !== String(form.id)));
      setSelectedId("");
      setForm(EMPTY_FORM);
      notifySuccess("Đã xóa buổi học khỏi hệ thống.", "Xóa lịch học thành công");
    } catch (error) {
      notifyError(error.message || "Không xóa được lịch học.", "Xóa lịch học thất bại");
    }
  };

  return (
    <div className="admin-workspace">
      <section className="admin-workspace__hero">
        <div className="admin-workspace__heading">
          <div className="admin-workspace__eyebrow">Schedule Ops</div>
          <h1 className="admin-workspace__title">Lịch học & lớp học phần</h1>
          <p className="admin-workspace__subtitle">Khu lịch học đã được gom lại theo tác vụ thực tế: danh sách dày hơn, conflict hiện riêng và biểu mẫu có thể chỉnh sửa ngay.</p>
        </div>
        <div className="admin-workspace__actions">
          <button className="admin-btn admin-btn--ghost" type="button" onClick={loadData}>Đồng bộ lại</button>
          <button className="admin-btn admin-btn--primary" type="button" onClick={() => { setSelectedId(""); setForm(EMPTY_FORM); }}>Tạo buổi học</button>
        </div>
      </section>

      <section className="admin-toolbar">
        <div className="admin-toolbar__left">
          <div className="admin-search-wrap">
            <SearchIcon />
            <input className="admin-search" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Tìm theo học phần, lớp, phòng, học kỳ..." />
          </div>
          <div className="admin-chip-group">
            <span className="admin-chip admin-chip--active">{filteredEntries.length} buổi học</span>
            <span className="admin-chip">{semesters.length} học kỳ</span>
          </div>
        </div>
      </section>

      <section className="admin-stats">
        <div className="admin-stat"><div className="admin-stat__label">Buổi học</div><div className="admin-stat__value">{entries.length}</div><div className="admin-stat__meta">Tổng số lịch đã đồng bộ</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Conflict</div><div className="admin-stat__value">{conflicts.length}</div><div className="admin-stat__meta">Cần rà soát để tránh trùng phòng</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Học kỳ</div><div className="admin-stat__value">{semesters.length}</div><div className="admin-stat__meta">Nguồn từ schedule-service</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Đang chọn</div><div className="admin-stat__value">{selectedEntry ? 1 : 0}</div><div className="admin-stat__meta">Sẵn sàng chỉnh sửa nhanh</div></div>
      </section>

      {status && <div className="admin-alert">{status}</div>}

      <section className="admin-grid">
        <div className="admin-card">
          <div className="admin-card__header">
            <div>
              <h2 className="admin-card__title">Danh sách buổi học</h2>
              <p className="admin-card__subtitle">Gom gọn học phần, thời gian và phòng vào cùng một hàng để giảm cảm giác loãng.</p>
            </div>
          </div>
          <div className="admin-list-table">
            <div className="admin-list-table__head" style={{ gridTemplateColumns: "minmax(0,2fr) 170px 170px 130px" }}>
              <div>Học phần</div>
              <div>Học kỳ</div>
              <div>Khung giờ</div>
              <div>Phòng</div>
            </div>
            <div className="admin-list-table__body admin-table-scroll">
              {filteredEntries.map((item) => (
                <button
                  type="button"
                  key={item.id}
                  className={`admin-list-table__row ${String(selectedId) === String(item.id) ? "is-selected" : ""}`}
                  style={{ gridTemplateColumns: "minmax(0,2fr) 170px 170px 130px" }}
                  onClick={() => setSelectedId(item.id)}
                >
                  <div>
                    <div className="admin-row-title">{item.courseName || item.courseCode || item.sectionCode}</div>
                    <div className="admin-row-subtitle">{item.sectionCode || "Lớp HP"} • {item.courseCode || "Chưa có mã"}</div>
                  </div>
                  <div className="admin-muted">{item.semesterName || "Chưa gán học kỳ"}</div>
                  <div className="admin-muted">{getDayLabel(item.dayOfWeek)} • {item.startTime} - {item.endTime}</div>
                  <div><span className="admin-pill admin-pill--gray">{item.roomIdFromMap || "Chưa gán"}</span></div>
                </button>
              ))}
              {!filteredEntries.length && <div className="admin-empty">Không có lịch học phù hợp với bộ lọc hiện tại.</div>}
            </div>
          </div>
        </div>

        <div className="admin-detail">
          <div className="admin-card admin-card--pad admin-card--soft">
            <div className="admin-workspace__eyebrow">Inspector</div>
            <h2 className="admin-card__title" style={{ marginBottom: 8 }}>{selectedEntry?.courseName || "Chưa chọn buổi học"}</h2>
            <p className="admin-card__subtitle" style={{ marginTop: 0 }}>{selectedEntry?.note || "Chọn một buổi học để xem nhanh học phần, phòng và khung giờ."}</p>
            <div className="admin-kv" style={{ marginTop: 16 }}>
              <div className="admin-kv__row"><span className="admin-kv__label">Lớp HP</span><span className="admin-kv__value">{selectedEntry?.sectionCode || "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Học kỳ</span><span className="admin-kv__value">{selectedEntry?.semesterName || "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Phòng</span><span className="admin-kv__value">{selectedEntry?.roomIdFromMap || "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Thời gian</span><span className="admin-kv__value">{selectedEntry ? `${selectedEntry.startTime} - ${selectedEntry.endTime}` : "-"}</span></div>
            </div>
          </div>
          <div className="admin-card admin-card--pad">
            <h3 className="admin-card__title" style={{ marginBottom: 12 }}>Conflict gần nhất</h3>
            <div className="admin-mini-list">
              {conflicts.slice(0, 6).map((item, index) => (
                <div className="admin-mini-item" key={item.id || index}>
                  <div>
                    <h4>{item.roomDisplayCode || item.roomIdFromMap || "Phòng chưa xác định"}</h4>
                    <p className="admin-muted">{item.reason || item.message || item.note || "Conflict cần kiểm tra"}</p>
                  </div>
                  <span className="admin-pill admin-pill--orange">Conflict</span>
                </div>
              ))}
              {!conflicts.length && <div className="admin-empty" style={{ paddingInline: 0 }}>Không có conflict nào được trả về.</div>}
            </div>
          </div>
        </div>
      </section>

      <section className="admin-card admin-card--pad" style={{ marginTop: 18 }}>
        <div style={{ display: "flex", justifyContent: "space-between", gap: 12, alignItems: "flex-start", marginBottom: 18, flexWrap: "wrap" }}>
          <div>
            <h2 className="admin-card__title">Biểu mẫu lịch học</h2>
            <p className="admin-card__subtitle">Dùng cho tạo và cập nhật nhanh buổi học phần từ giao diện quản trị.</p>
          </div>
          <span className="admin-chip">{scheduleGatewayApi.routeMap.entries}</span>
        </div>

        <div className="admin-form-grid admin-form-grid--4">
          <div className="admin-field"><label>Học kỳ</label><input className="admin-input" value={form.semesterName} onChange={(event) => setForm((current) => ({ ...current, semesterName: event.target.value }))} placeholder="Ví dụ: HK2-2026" /></div>
          <div className="admin-field"><label>Mã học phần</label><input className="admin-input" value={form.courseCode} onChange={(event) => setForm((current) => ({ ...current, courseCode: event.target.value }))} /></div>
          <div className="admin-field"><label>Tên học phần</label><input className="admin-input" value={form.courseName} onChange={(event) => setForm((current) => ({ ...current, courseName: event.target.value }))} /></div>
          <div className="admin-field"><label>Mã lớp HP</label><input className="admin-input" value={form.sectionCode} onChange={(event) => setForm((current) => ({ ...current, sectionCode: event.target.value }))} /></div>
          <div className="admin-field"><label>Phòng</label><input className="admin-input" value={form.roomIdFromMap} onChange={(event) => setForm((current) => ({ ...current, roomIdFromMap: event.target.value }))} /></div>
          <div className="admin-field"><label>Thứ</label><select className="admin-select" value={form.dayOfWeek} onChange={(event) => setForm((current) => ({ ...current, dayOfWeek: Number(event.target.value) }))}>{scheduleDayOptions.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}</select></div>
          <div className="admin-field"><label>Bắt đầu</label><input className="admin-input" type="time" value={form.startTime} onChange={(event) => setForm((current) => ({ ...current, startTime: event.target.value }))} /></div>
          <div className="admin-field"><label>Kết thúc</label><input className="admin-input" type="time" value={form.endTime} onChange={(event) => setForm((current) => ({ ...current, endTime: event.target.value }))} /></div>
          <div className="admin-field"><label>Ngày bắt đầu</label><input className="admin-input" type="date" value={form.startDate} onChange={(event) => setForm((current) => ({ ...current, startDate: event.target.value }))} /></div>
          <div className="admin-field"><label>Ngày kết thúc</label><input className="admin-input" type="date" value={form.endDate} onChange={(event) => setForm((current) => ({ ...current, endDate: event.target.value }))} /></div>
        </div>
        <div className="admin-field" style={{ marginTop: 16 }}><label>Ghi chú</label><textarea className="admin-textarea" value={form.note} onChange={(event) => setForm((current) => ({ ...current, note: event.target.value }))} /></div>
        <div className="admin-actions-bar">
          <div className="admin-actions-bar__left"><button type="button" className="admin-btn admin-btn--ghost" onClick={() => setForm(EMPTY_FORM)}>Làm mới form</button></div>
          <div className="admin-actions-bar__right"><button type="button" className="admin-btn admin-btn--primary" onClick={saveEntry}>Lưu lịch học</button><button type="button" className="admin-btn admin-btn--danger" onClick={deleteEntry}>Xóa</button></div>
        </div>
      </section>
    </div>
  );
}

export default AdminClassSchedulesConnected;
