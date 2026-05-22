/* eslint-disable react-hooks/set-state-in-effect, react-hooks/exhaustive-deps */
import React, { useEffect, useMemo, useState } from "react";
import { contentApi } from "../../../../../services/api";
import { contentGatewayApi } from "../../../../../services/adminGateway";
import { notifyError, notifyInfo, notifySuccess, notifyWarning } from "../../../../../utils/feedback";
import "../AdminWorkspace.css";

const EMPTY_FORM = {
  id: "",
  title: "",
  slug: "",
  group: "student",
  status: "DRAFT",
  visibility: "PUBLIC",
  summary: "",
};

const normalize = (value) => String(value || "").trim().toLowerCase();
const toneForStatus = (status) => {
  switch (String(status || "").toUpperCase()) {
    case "PUBLISHED": return "green";
    case "DRAFT": return "gray";
    case "PENDING": return "orange";
    default: return "purple";
  }
};
const toneForGroup = (group) => {
  switch (String(group || "").toLowerCase()) {
    case "admission": return "blue";
    case "tuition": return "orange";
    case "student": return "purple";
    default: return "gray";
  }
};

const SearchIcon = () => (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
    <circle cx="11" cy="11" r="7" />
    <line x1="21" y1="21" x2="16.65" y2="16.65" />
  </svg>
);

const AdminContentManagementConnected = () => {
  const [pages, setPages] = useState([]);
  const [organizations, setOrganizations] = useState([]);
  const [status, setStatus] = useState("");
  const [group, setGroup] = useState("");
  const [selectedId, setSelectedId] = useState("");
  const [form, setForm] = useState(EMPTY_FORM);
  const [search, setSearch] = useState("");

  const loadData = async () => {
    try {
      const [pageResult, organizationResult] = await Promise.all([
        contentApi.pages({ group }),
        contentApi.adminOrganizations(),
      ]);
      const mergedPages = contentGatewayApi.mergePages(Array.isArray(pageResult) ? pageResult : []);
      setPages(mergedPages);
      setOrganizations(Array.isArray(organizationResult) ? organizationResult : []);
      setSelectedId((current) => current || mergedPages[0]?.id || "");
      setStatus("");
      notifyInfo(`Đã nạp ${mergedPages.length} nội dung quản trị.`, "Quản lý nội dung");
    } catch (error) {
      const message = error.message || "Không tải được nội dung.";
      setStatus(message);
      notifyError(message, "Tải quản trị nội dung thất bại");
    }
  };

  useEffect(() => {
    loadData();
  }, [group]);

  useEffect(() => {
    const selected = pages.find((item) => String(item.id) === String(selectedId));
    if (selected) {
      setForm({
        id: selected.id,
        title: selected.title || "",
        slug: selected.slug || "",
        group: selected.group || "student",
        status: selected.status || "DRAFT",
        visibility: selected.visibility || "PUBLIC",
        summary: selected.summary || selected.description || "",
      });
    } else {
      setForm(EMPTY_FORM);
    }
  }, [pages, selectedId]);

  const summary = useMemo(() => {
    const published = pages.filter((page) => String(page.status).toUpperCase() === "PUBLISHED").length;
    const draft = pages.filter((page) => String(page.status).toUpperCase() === "DRAFT").length;
    const internal = pages.filter((page) => String(page.visibility).toUpperCase() === "INTERNAL").length;
    return [
      { label: "Tổng nội dung", value: pages.length, meta: "Kho dữ liệu đang hiển thị" },
      { label: "Đã xuất bản", value: published, meta: "Nội dung live trên UI" },
      { label: "Bản nháp", value: draft, meta: "Cần rà soát hoặc chờ duyệt" },
      { label: "Nội dung nội bộ", value: internal || organizations.length, meta: `${organizations.length} đơn vị liên kết` },
    ];
  }, [pages, organizations]);

  const filteredPages = useMemo(() => {
    const needle = normalize(search);
    return pages.filter((page) => !needle || normalize(`${page.title} ${page.slug} ${page.group} ${page.status} ${page.summary}`).includes(needle));
  }, [pages, search]);

  const selectedPage = useMemo(
    () => pages.find((page) => String(page.id) === String(selectedId)) || null,
    [pages, selectedId],
  );

  const handleFormChange = (field) => (event) => {
    setForm((current) => ({ ...current, [field]: event.target.value }));
  };

  const handleCreateNew = () => {
    setSelectedId("");
    setForm({ ...EMPTY_FORM, slug: `noi-dung-${Date.now()}` });
    notifyInfo("Đã mở form tạo nội dung mới.", "Tạo nội dung");
  };

  const handleSave = async (nextStatus) => {
    if (!form.title.trim() || !form.slug.trim()) {
      notifyWarning("Vui lòng nhập tiêu đề và slug trước khi lưu.", "Thiếu thông tin");
      return;
    }

    const saved = await contentGatewayApi.savePage({
      ...selectedPage,
      ...form,
      status: nextStatus || form.status,
    });

    setPages((current) => {
      const index = current.findIndex((item) => String(item.id) === String(saved.id));
      if (index >= 0) {
        const next = [...current];
        next[index] = { ...current[index], ...saved };
        return next;
      }
      return [saved, ...current];
    });
    setSelectedId(saved.id);
    notifySuccess(
      nextStatus === "PUBLISHED" ? "Đã xuất bản nội dung trên UI quản trị." : "Đã lưu bản nháp nội dung.",
      nextStatus === "PUBLISHED" ? "Xuất bản thành công" : "Lưu nháp thành công",
    );
  };

  const handleDelete = async () => {
    if (!form.id) {
      notifyWarning("Hãy chọn nội dung cần xoá.", "Chưa chọn nội dung");
      return;
    }

    await contentGatewayApi.deletePage(form.id);
    setPages((current) => current.filter((item) => String(item.id) !== String(form.id)));
    setSelectedId("");
    setForm(EMPTY_FORM);
    notifySuccess("Đã xoá nội dung khỏi UI quản trị.", "Xoá thành công");
  };

  return (
    <div className="admin-workspace">
      <section className="admin-workspace__hero">
        <div className="admin-workspace__heading">
          <div className="admin-workspace__eyebrow">Content Workspace</div>
          <h1 className="admin-workspace__title">Quản lý nội dung</h1>
          <p className="admin-workspace__subtitle">
            Tôi đã nén lại bố cục để phần tiêu đề dài, slug và trạng thái hiển thị gọn hơn. Danh sách bên trái ưu tiên quét nhanh,
            cột phải ưu tiên xem chi tiết và thao tác ngay.
          </p>
        </div>
        <div className="admin-workspace__actions">
          <button className="admin-btn admin-btn--ghost" type="button" onClick={loadData}>Đồng bộ lại</button>
          <button className="admin-btn admin-btn--primary" type="button" onClick={handleCreateNew}>Tạo nội dung mới</button>
        </div>
      </section>

      <section className="admin-toolbar">
        <div className="admin-toolbar__left">
          <div className="admin-search-wrap">
            <SearchIcon />
            <input className="admin-search" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Tìm theo tiêu đề, slug, trạng thái..." />
          </div>
          <select className="admin-select" style={{ width: 180 }} value={group} onChange={(event) => setGroup(event.target.value)}>
            <option value="">Tất cả nhóm</option>
            <option value="admission">Admission</option>
            <option value="tuition">Tuition</option>
            <option value="student">Student</option>
          </select>
        </div>
        <div className="admin-toolbar__right">
          <div className="admin-chip-group">
            <span className="admin-chip admin-chip--active">{filteredPages.length} bản ghi</span>
            <span className="admin-chip">Route: {contentGatewayApi.routeMap.pages}</span>
          </div>
        </div>
      </section>

      <section className="admin-stats">
        {summary.map((item) => (
          <div className="admin-stat" key={item.label}>
            <div className="admin-stat__label">{item.label}</div>
            <div className="admin-stat__value">{item.value}</div>
            <div className="admin-stat__meta">{item.meta}</div>
          </div>
        ))}
      </section>

      {status && <div className="admin-alert">{status}</div>}

      <section className="admin-grid">
        <div className="admin-card">
          <div className="admin-card__header">
            <div>
              <h2 className="admin-card__title">Danh sách nội dung</h2>
              <p className="admin-card__subtitle">Thu gọn mô tả, giữ rõ nhóm, trạng thái và visibility để rà soát nhanh.</p>
            </div>
          </div>
          <div className="admin-list-table">
            <div className="admin-list-table__head" style={{ gridTemplateColumns: "minmax(0,2.3fr) 140px 140px 120px" }}>
              <div>Nội dung</div>
              <div>Nhóm</div>
              <div>Trạng thái</div>
              <div>Hiển thị</div>
            </div>
            <div className="admin-list-table__body admin-table-scroll">
              {filteredPages.map((page) => (
                <button
                  type="button"
                  key={page.id}
                  className={`admin-list-table__row ${String(selectedId) === String(page.id) ? "is-selected" : ""}`}
                  style={{ gridTemplateColumns: "minmax(0,2.3fr) 140px 140px 120px" }}
                  onClick={() => setSelectedId(page.id)}
                >
                  <div>
                    <div className="admin-row-title">{page.title || page.slug || page.id}</div>
                    <div className="admin-row-subtitle">{page.slug} • {page.summary || page.description || "Chưa có mô tả tóm tắt"}</div>
                  </div>
                  <div><span className={`admin-pill admin-pill--${toneForGroup(page.group)}`}>{page.group || "unknown"}</span></div>
                  <div><span className={`admin-pill admin-pill--${toneForStatus(page.status)}`}>{page.status || "DRAFT"}</span></div>
                  <div className="admin-muted">{page.visibility || "PUBLIC"}</div>
                </button>
              ))}
              {!filteredPages.length && <div className="admin-empty">Không có nội dung phù hợp với bộ lọc hiện tại.</div>}
            </div>
          </div>
        </div>

        <div className="admin-detail">
          <div className="admin-card admin-card--pad admin-card--soft">
            <div className="admin-workspace__eyebrow">Inspector</div>
            <h2 className="admin-card__title" style={{ marginBottom: 8 }}>{selectedPage?.title || "Chưa chọn nội dung"}</h2>
            <p className="admin-card__subtitle" style={{ marginTop: 0 }}>
              {selectedPage?.summary || selectedPage?.description || "Chọn một bản ghi ở bảng bên trái để xem chi tiết nhanh."}
            </p>
            <div className="admin-kv" style={{ marginTop: 16 }}>
              <div className="admin-kv__row"><span className="admin-kv__label">Slug</span><span className="admin-kv__value">{selectedPage?.slug || "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Nhóm</span><span className="admin-kv__value">{selectedPage?.group || "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Trạng thái</span><span className="admin-kv__value">{selectedPage?.status || "-"}</span></div>
              <div className="admin-kv__row"><span className="admin-kv__label">Hiển thị</span><span className="admin-kv__value">{selectedPage?.visibility || "-"}</span></div>
            </div>
          </div>

          <div className="admin-card admin-card--pad">
            <h3 className="admin-card__title" style={{ marginBottom: 12 }}>Đơn vị nội dung</h3>
            <div className="admin-mini-list">
              {organizations.slice(0, 6).map((organization) => (
                <div className="admin-mini-item" key={organization.id}>
                  <div>
                    <h4>{organization.name}</h4>
                    <p className="admin-muted">ID: {organization.id}</p>
                  </div>
                  <span className="admin-pill admin-pill--gray">{organization.type}</span>
                </div>
              ))}
              {!organizations.length && <div className="admin-empty" style={{ paddingInline: 0 }}>Chưa có đơn vị nội dung.</div>}
            </div>
          </div>
        </div>
      </section>

      <section className="admin-card admin-card--pad" style={{ marginTop: 18 }}>
        <div style={{ display: "flex", justifyContent: "space-between", gap: 12, alignItems: "flex-start", marginBottom: 18, flexWrap: "wrap" }}>
          <div>
            <h2 className="admin-card__title">Biểu mẫu nội dung</h2>
            <p className="admin-card__subtitle">Bố cục form đã gom nhóm rõ hơn để tạo, chỉnh sửa và xuất bản không bị rối mắt.</p>
          </div>
          <span className="admin-chip">Gateway stub + backend thực</span>
        </div>

        <div className="admin-form-grid admin-form-grid--2">
          <div className="admin-field">
            <label>Tiêu đề</label>
            <input className="admin-input" value={form.title} onChange={handleFormChange("title")} placeholder="Nhập tiêu đề nội dung" />
          </div>
          <div className="admin-field">
            <label>Slug</label>
            <input className="admin-input" value={form.slug} onChange={handleFormChange("slug")} placeholder="duong-dan-noi-dung" />
          </div>
          <div className="admin-field">
            <label>Nhóm</label>
            <select className="admin-select" value={form.group} onChange={handleFormChange("group")}>
              <option value="student">Student</option>
              <option value="admission">Admission</option>
              <option value="tuition">Tuition</option>
            </select>
          </div>
          <div className="admin-field">
            <label>Hiển thị</label>
            <select className="admin-select" value={form.visibility} onChange={handleFormChange("visibility")}>
              <option value="PUBLIC">PUBLIC</option>
              <option value="INTERNAL">INTERNAL</option>
              <option value="PRIVATE">PRIVATE</option>
            </select>
          </div>
        </div>

        <div className="admin-field" style={{ marginTop: 16 }}>
          <label>Tóm tắt / mô tả</label>
          <textarea className="admin-textarea" value={form.summary} onChange={handleFormChange("summary")} placeholder="Nhập phần tóm tắt ngắn để preview gọn hơn trên danh sách" />
        </div>

        <div className="admin-actions-bar">
          <div className="admin-actions-bar__left">
            <button type="button" className="admin-btn admin-btn--ghost" onClick={handleCreateNew}>Làm mới form</button>
          </div>
          <div className="admin-actions-bar__right">
            <button type="button" className="admin-btn admin-btn--soft" onClick={() => handleSave("DRAFT")}>Lưu nháp</button>
            <button type="button" className="admin-btn admin-btn--primary" onClick={() => handleSave("PUBLISHED")}>Xuất bản</button>
            <button type="button" className="admin-btn admin-btn--danger" onClick={handleDelete}>Xoá</button>
          </div>
        </div>
      </section>
    </div>
  );
};

export default AdminContentManagementConnected;
