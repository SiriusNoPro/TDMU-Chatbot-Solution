/* eslint-disable react-hooks/set-state-in-effect, react-hooks/exhaustive-deps */
import React, { useEffect, useMemo, useState } from "react";
import { contentApi } from "../../../../../services/api";
import { contentGatewayApi } from "../../../../../services/adminGateway";
import { notifyError, notifyInfo, notifySuccess, notifyWarning } from "../../../../../utils/feedback";
import "../AdminWorkspace.css";

const EMPTY_FAQ = { id: "", question: "", answer: "", moduleCode: "GENERAL", visibility: "PUBLIC" };
const EMPTY_PROCEDURE = { id: "", name: "", description: "", code: "", visibility: "PUBLIC" };
const normalize = (value) => String(value || "").trim().toLowerCase();

const SearchIcon = () => (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
    <circle cx="11" cy="11" r="7" />
    <line x1="21" y1="21" x2="16.65" y2="16.65" />
  </svg>
);

const AdminFaqProcedureConnected = () => {
  const [faqs, setFaqs] = useState([]);
  const [procedures, setProcedures] = useState([]);
  const [faqCategories, setFaqCategories] = useState([]);
  const [procedureCategories, setProcedureCategories] = useState([]);
  const [query, setQuery] = useState("");
  const [mode, setMode] = useState("faq");
  const [status, setStatus] = useState("");
  const [selectedId, setSelectedId] = useState("");
  const [faqForm, setFaqForm] = useState(EMPTY_FAQ);
  const [procedureForm, setProcedureForm] = useState(EMPTY_PROCEDURE);

  const loadData = async () => {
    try {
      const [faqResult, procedureResult, faqCategoryResult, procedureCategoryResult] = await Promise.all([
        contentApi.adminFaqs({ query }),
        contentApi.adminProcedures({ query }),
        contentApi.faqCategories(),
        contentApi.procedureCategories(),
      ]);
      const mergedFaqs = contentGatewayApi.mergeFaqs(Array.isArray(faqResult) ? faqResult : []);
      const mergedProcedures = contentGatewayApi.mergeProcedures(Array.isArray(procedureResult) ? procedureResult : []);
      setFaqs(mergedFaqs);
      setProcedures(mergedProcedures);
      setFaqCategories(Array.isArray(faqCategoryResult) ? faqCategoryResult : []);
      setProcedureCategories(Array.isArray(procedureCategoryResult) ? procedureCategoryResult : []);
      setSelectedId((current) => current || (mode === "faq" ? mergedFaqs[0]?.id : mergedProcedures[0]?.id) || "");
      setStatus("");
      notifyInfo(`FAQ: ${mergedFaqs.length}, thủ tục: ${mergedProcedures.length}.`, "FAQ & thủ tục");
    } catch (error) {
      const message = error.message || "Không tải được FAQ/thủ tục.";
      setStatus(message);
      notifyError(message, "Tải FAQ và thủ tục thất bại");
    }
  };

  useEffect(() => {
    loadData();
  }, [query]);

  const rows = useMemo(() => (
    mode === "faq"
      ? faqs.map((item) => ({ id: item.id, title: item.question, body: item.answer || item.content || "", code: item.moduleCode, type: "FAQ", visibility: item.visibility, raw: item }))
      : procedures.map((item) => ({ id: item.id, title: item.name, body: item.description || item.content || "", code: item.code || item.location || "", type: "THU TỤC", visibility: item.visibility, raw: item }))
  ), [faqs, mode, procedures]);

  const filteredRows = useMemo(() => {
    const needle = normalize(query);
    return rows.filter((row) => !needle || normalize(`${row.title} ${row.body} ${row.code} ${row.visibility}`).includes(needle));
  }, [query, rows]);

  useEffect(() => {
    const selected = rows.find((row) => String(row.id) === String(selectedId));
    if (!selected) {
      if (mode === "faq") setFaqForm(EMPTY_FAQ);
      else setProcedureForm(EMPTY_PROCEDURE);
      return;
    }

    if (mode === "faq") {
      setFaqForm({
        id: selected.raw.id,
        question: selected.raw.question || "",
        answer: selected.raw.answer || selected.raw.content || "",
        moduleCode: selected.raw.moduleCode || "GENERAL",
        visibility: selected.raw.visibility || "PUBLIC",
      });
    } else {
      setProcedureForm({
        id: selected.raw.id,
        name: selected.raw.name || "",
        description: selected.raw.description || selected.raw.content || "",
        code: selected.raw.code || "",
        visibility: selected.raw.visibility || "PUBLIC",
      });
    }
  }, [mode, rows, selectedId]);

  const handleNew = () => {
    setSelectedId("");
    if (mode === "faq") {
      setFaqForm({ ...EMPTY_FAQ, moduleCode: faqCategories[0]?.moduleCode || "GENERAL" });
    } else {
      setProcedureForm(EMPTY_PROCEDURE);
    }
    notifyInfo(`Đã mở form tạo ${mode === "faq" ? "FAQ" : "thủ tục"} mới.`, "Tạo mới");
  };

  const handleSave = async () => {
    if (mode === "faq") {
      if (!faqForm.question.trim() || !faqForm.answer.trim()) {
        notifyWarning("Vui lòng nhập câu hỏi và câu trả lời.", "Thiếu dữ liệu FAQ");
        return;
      }
      const saved = await contentGatewayApi.saveFaq({ ...faqForm });
      setFaqs((current) => {
        const index = current.findIndex((item) => String(item.id) === String(saved.id));
        if (index >= 0) {
          const next = [...current];
          next[index] = { ...current[index], ...saved };
          return next;
        }
        return [saved, ...current];
      });
      setSelectedId(saved.id);
      notifySuccess("Đã lưu FAQ trên UI quản trị.", "Lưu FAQ thành công");
      return;
    }

    if (!procedureForm.name.trim() || !procedureForm.description.trim()) {
      notifyWarning("Vui lòng nhập tên và mô tả thủ tục.", "Thiếu dữ liệu thủ tục");
      return;
    }
    const saved = await contentGatewayApi.saveProcedure({ ...procedureForm });
    setProcedures((current) => {
      const index = current.findIndex((item) => String(item.id) === String(saved.id));
      if (index >= 0) {
        const next = [...current];
        next[index] = { ...current[index], ...saved };
        return next;
      }
      return [saved, ...current];
    });
    setSelectedId(saved.id);
    notifySuccess("Đã lưu thủ tục trên UI quản trị.", "Lưu thủ tục thành công");
  };

  const handleDelete = async () => {
    if (!selectedId) {
      notifyWarning("Chưa chọn dữ liệu để xoá.", "Chưa chọn dữ liệu");
      return;
    }
    if (mode === "faq") {
      await contentGatewayApi.deleteFaq(selectedId);
      setFaqs((current) => current.filter((item) => String(item.id) !== String(selectedId)));
    } else {
      await contentGatewayApi.deleteProcedure(selectedId);
      setProcedures((current) => current.filter((item) => String(item.id) !== String(selectedId)));
    }
    setSelectedId("");
    notifySuccess(`Đã xoá ${mode === "faq" ? "FAQ" : "thủ tục"}.`, "Xoá thành công");
  };

  const faqCategoriesView = faqCategories.map((category) => category.moduleCode || category.name || category.id);
  const procedureCategoriesView = procedureCategories.map((category) => category.name || category.code || category.id);
  const selectedRow = filteredRows.find((row) => String(row.id) === String(selectedId)) || rows.find((row) => String(row.id) === String(selectedId)) || null;

  return (
    <div className="admin-workspace">
      <section className="admin-workspace__hero">
        <div className="admin-workspace__heading">
          <div className="admin-workspace__eyebrow">Knowledge Base</div>
          <h1 className="admin-workspace__title">FAQ & thủ tục</h1>
          <p className="admin-workspace__subtitle">
            Giao diện mới tăng mật độ thông tin theo đúng kiểu màn hình tác nghiệp: bên trái là danh sách dày hơn để quét nhanh,
            bên phải là preview, danh mục và form chỉnh sửa để không còn cảm giác quá thưa như trước.
          </p>
        </div>
        <div className="admin-workspace__actions">
          <button className="admin-btn admin-btn--ghost" type="button" onClick={loadData}>Đồng bộ lại</button>
          <button className="admin-btn admin-btn--primary" type="button" onClick={handleNew}>Tạo mới</button>
        </div>
      </section>

      <section className="admin-toolbar">
        <div className="admin-toolbar__left">
          <div className="admin-search-wrap">
            <SearchIcon />
            <input className="admin-search" placeholder="Tìm câu hỏi, thủ tục, mã danh mục..." value={query} onChange={(event) => setQuery(event.target.value)} />
          </div>
          <div className="admin-segmented">
            <button className={`admin-segmented__btn ${mode === "faq" ? "is-active" : ""}`} type="button" onClick={() => setMode("faq")}>FAQ</button>
            <button className={`admin-segmented__btn ${mode === "procedure" ? "is-active" : ""}`} type="button" onClick={() => setMode("procedure")}>Thủ tục</button>
          </div>
        </div>
        <div className="admin-toolbar__right">
          <div className="admin-chip-group">
            <span className="admin-chip admin-chip--active">{filteredRows.length} mục hiển thị</span>
            <span className="admin-chip">{mode === "faq" ? contentGatewayApi.routeMap.faqs : contentGatewayApi.routeMap.procedures}</span>
          </div>
        </div>
      </section>

      <section className="admin-stats">
        <div className="admin-stat"><div className="admin-stat__label">Tổng FAQ</div><div className="admin-stat__value">{faqs.length}</div><div className="admin-stat__meta">{faqCategories.length} danh mục</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Thủ tục</div><div className="admin-stat__value">{procedures.length}</div><div className="admin-stat__meta">{procedureCategories.length} nhóm thủ tục</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Đang xem</div><div className="admin-stat__value">{filteredRows.length}</div><div className="admin-stat__meta">Chế độ {mode === "faq" ? "FAQ" : "Thủ tục"}</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Khả năng tra cứu</div><div className="admin-stat__value">{faqCategories.length + procedureCategories.length}</div><div className="admin-stat__meta">Tổng danh mục phục vụ lọc</div></div>
      </section>

      {status && <div className="admin-alert">{status}</div>}

      <section className="admin-grid">
        <div className="admin-card">
          <div className="admin-card__header">
            <div>
              <h2 className="admin-card__title">Danh sách {mode === "faq" ? "FAQ" : "thủ tục"}</h2>
              <p className="admin-card__subtitle">Các dòng đã được nén lại để không còn trống trải và vẫn đọc nhanh được tiêu đề + mô tả.</p>
            </div>
          </div>
          <div className="admin-list-table">
            <div className="admin-list-table__head" style={{ gridTemplateColumns: "minmax(0,2.2fr) 150px 120px" }}>
              <div>Nội dung</div>
              <div>Loại / mã</div>
              <div>Hiển thị</div>
            </div>
            <div className="admin-list-table__body admin-table-scroll">
              {filteredRows.map((row) => (
                <button
                  type="button"
                  key={`${row.type}-${row.id}`}
                  className={`admin-list-table__row ${String(selectedId) === String(row.id) ? "is-selected" : ""}`}
                  style={{ gridTemplateColumns: "minmax(0,2.2fr) 150px 120px" }}
                  onClick={() => setSelectedId(row.id)}
                >
                  <div>
                    <div className="admin-row-title">{row.title}</div>
                    <div className="admin-row-subtitle">{row.body || "Chưa có mô tả chi tiết"}</div>
                  </div>
                  <div>
                    <span className={`admin-pill admin-pill--${mode === "faq" ? "blue" : "purple"}`}>{row.type}</span>
                    {row.code ? <div className="admin-row-subtitle" style={{ marginTop: 8 }}>{row.code}</div> : null}
                  </div>
                  <div className="admin-muted">{row.visibility}</div>
                </button>
              ))}
              {!filteredRows.length && <div className="admin-empty">Không có dữ liệu khớp với bộ lọc hiện tại.</div>}
            </div>
          </div>
        </div>

        <div className="admin-detail">
          <div className="admin-card admin-card--pad admin-card--soft">
            <div className="admin-workspace__eyebrow">Preview</div>
            <h2 className="admin-card__title" style={{ marginBottom: 8 }}>{selectedRow?.title || "Chưa chọn bản ghi"}</h2>
            <p className="admin-card__subtitle" style={{ marginTop: 0 }}>{selectedRow?.body || "Chọn một mục để xem nhanh nội dung và chỉnh sửa ở form bên dưới."}</p>
            <div className="admin-kv" style={{ marginTop: 16 }}>
              <div className="admin-kv__row"><span className="admin-kv__label">Loại</span><span className="admin-kv__value">{selectedRow?.type || "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Mã / module</span><span className="admin-kv__value">{selectedRow?.code || "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Visibility</span><span className="admin-kv__value">{selectedRow?.visibility || "-"}</span></div>
            </div>
          </div>

          <div className="admin-card admin-card--pad">
            <h3 className="admin-card__title" style={{ marginBottom: 12 }}>Danh mục gợi ý</h3>
            <div className="admin-tag-cloud">
              {(mode === "faq" ? faqCategoriesView : procedureCategoriesView).map((category) => (
                <span key={category} className="admin-pill admin-pill--gray">{category}</span>
              ))}
              {!(mode === "faq" ? faqCategoriesView.length : procedureCategoriesView.length) && <div className="admin-empty" style={{ paddingInline: 0 }}>Chưa có danh mục.</div>}
            </div>
          </div>
        </div>
      </section>

      <section className="admin-card admin-card--pad" style={{ marginTop: 18 }}>
        <div style={{ display: "flex", justifyContent: "space-between", gap: 12, alignItems: "flex-start", marginBottom: 18, flexWrap: "wrap" }}>
          <div>
            <h2 className="admin-card__title">Biểu mẫu quản trị {mode === "faq" ? "FAQ" : "thủ tục"}</h2>
            <p className="admin-card__subtitle">Phần nhập liệu đã gom thành khối rõ ràng hơn để thao tác nhanh mà không để khoảng trắng dư thừa.</p>
          </div>
          <span className="admin-chip">{mode === "faq" ? "Kho tri thức nhanh" : "Quy trình & biểu mẫu"}</span>
        </div>

        {mode === "faq" ? (
          <>
            <div className="admin-form-grid admin-form-grid--2">
              <div className="admin-field">
                <label>Câu hỏi</label>
                <input className="admin-input" value={faqForm.question} onChange={(event) => setFaqForm((current) => ({ ...current, question: event.target.value }))} placeholder="Nhập câu hỏi cần hiển thị" />
              </div>
              <div className="admin-field">
                <label>Module code</label>
                <select className="admin-select" value={faqForm.moduleCode} onChange={(event) => setFaqForm((current) => ({ ...current, moduleCode: event.target.value }))}>
                  {faqCategoriesView.length ? faqCategoriesView.map((item) => <option key={item} value={item}>{item}</option>) : <option value="GENERAL">GENERAL</option>}
                </select>
              </div>
            </div>
            <div className="admin-field" style={{ marginTop: 16 }}>
              <label>Trả lời</label>
              <textarea className="admin-textarea" value={faqForm.answer} onChange={(event) => setFaqForm((current) => ({ ...current, answer: event.target.value }))} placeholder="Nhập câu trả lời ngắn gọn, rõ nghĩa" />
            </div>
          </>
        ) : (
          <>
            <div className="admin-form-grid admin-form-grid--2">
              <div className="admin-field">
                <label>Tên thủ tục</label>
                <input className="admin-input" value={procedureForm.name} onChange={(event) => setProcedureForm((current) => ({ ...current, name: event.target.value }))} placeholder="Nhập tên thủ tục" />
              </div>
              <div className="admin-field">
                <label>Mã / ký hiệu</label>
                <input className="admin-input" value={procedureForm.code} onChange={(event) => setProcedureForm((current) => ({ ...current, code: event.target.value }))} placeholder="Ví dụ: CTSV-01" />
              </div>
            </div>
            <div className="admin-field" style={{ marginTop: 16 }}>
              <label>Mô tả thủ tục</label>
              <textarea className="admin-textarea" value={procedureForm.description} onChange={(event) => setProcedureForm((current) => ({ ...current, description: event.target.value }))} placeholder="Nhập nội dung mô tả, điều kiện và luồng xử lý" />
            </div>
          </>
        )}

        <div className="admin-actions-bar">
          <div className="admin-actions-bar__left">
            <button type="button" className="admin-btn admin-btn--ghost" onClick={handleNew}>Làm mới form</button>
          </div>
          <div className="admin-actions-bar__right">
            <button type="button" className="admin-btn admin-btn--primary" onClick={handleSave}>Lưu</button>
            <button type="button" className="admin-btn admin-btn--danger" onClick={handleDelete}>Xoá</button>
          </div>
        </div>
      </section>
    </div>
  );
};

export default AdminFaqProcedureConnected;
