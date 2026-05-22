import React, { useEffect, useMemo, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { supportApi } from "../../../../../services/api";
import { APP_ROUTES, buildUrl } from "../../../../../utils/appRoutes";
import { notifyError, notifyInfo, notifySuccess, notifyWarning } from "../../../../../utils/feedback";
import "./SupportSection.css";

const initialTicket = {
  requesterName: "",
  requesterEmail: "",
  categoryId: "",
  priority: "MEDIUM",
  subject: "",
  description: "",
};

const getStatusText = (status) => {
  const value = String(status || "").toUpperCase();
  if (value === "NEW") return "Mới";
  if (value === "IN_PROGRESS") return "Đang xử lý";
  if (value === "RESOLVED") return "Đã giải quyết";
  if (value === "CLOSED") return "Đã đóng";
  if (value === "CANCELLED") return "Đã hủy";
  return status || "Chưa rõ";
};

const buildPrefill = (q = "", source = "") => {
  const message = String(q || "").trim();
  if (!message) return null;

  const subject = message.length > 72 ? `${message.slice(0, 69)}...` : message;
  return {
    subject,
    description: [
      `Nguồn gửi: ${source || "web-ui"}`,
      "Nội dung người dùng nhập:",
      message,
    ].join("\n"),
  };
};

const SupportSectionConnected = () => {
  const [searchParams] = useSearchParams();
  const [categories, setCategories] = useState([]);
  const [ticketForm, setTicketForm] = useState(initialTicket);
  const [trackCode, setTrackCode] = useState("");
  const [trackedTicket, setTrackedTicket] = useState(null);
  const [status, setStatus] = useState("");
  const [loading, setLoading] = useState(false);

  const prefillQuery = searchParams.get("q") || "";
  const prefillSource = searchParams.get("source") || "";

  useEffect(() => {
    supportApi
      .categories()
      .then((items) => {
        setCategories(items);
        if (items[0]?.id) {
          setTicketForm((current) => ({
            ...current,
            categoryId: current.categoryId || String(items[0].id),
          }));
        }
        notifyInfo(`Đã tải ${items.length} danh mục hỗ trợ.`, "Trang hỗ trợ sẵn sàng");
      })
      .catch((error) => {
        const message = error.message || "Không tải được danh mục hỗ trợ.";
        setStatus(message);
        notifyError(message, "Tải danh mục thất bại");
      });
  }, []);

  useEffect(() => {
    const nextPrefill = buildPrefill(prefillQuery, prefillSource);
    if (!nextPrefill) return;

    setTicketForm((current) => ({
      ...current,
      subject: current.subject || nextPrefill.subject,
      description: current.description || nextPrefill.description,
    }));
  }, [prefillQuery, prefillSource]);

  const selectedCategory = useMemo(
    () => categories.find((category) => String(category.id) === String(ticketForm.categoryId)),
    [categories, ticketForm.categoryId],
  );

  const updateTicketField = (field) => (event) => {
    setTicketForm((current) => ({ ...current, [field]: event.target.value }));
  };

  const submitTicket = async (event) => {
    event.preventDefault();
    if (!ticketForm.subject.trim() || !ticketForm.description.trim()) {
      const message = "Vui lòng nhập tiêu đề và mô tả yêu cầu hỗ trợ.";
      setStatus(message);
      notifyWarning(message, "Thiếu nội dung ticket");
      return;
    }

    setLoading(true);
    setStatus("");

    try {
      const created = await supportApi.createTicket({
        categoryId: Number(ticketForm.categoryId),
        subject: ticketForm.subject,
        description: [
          ticketForm.description,
          ticketForm.requesterName ? `Người gửi: ${ticketForm.requesterName}` : "",
          ticketForm.requesterEmail ? `Email: ${ticketForm.requesterEmail}` : "",
        ].filter(Boolean).join("\n"),
        requesterIdFromAuth: null,
        requesterRoleScope: "GUEST",
        requesterName: ticketForm.requesterName || null,
        requesterEmail: ticketForm.requesterEmail || null,
        priority: ticketForm.priority,
        relatedLocation: null,
        relatedRoomIdFromMap: null,
        sourcePage: prefillSource || "web-support",
        assignedUnitIdFromContent: selectedCategory?.handlingUnitIdFromContent ?? null,
        assignedUserIdFromAuth: null,
      });

      setStatus(`Đã tạo ticket ${created.code}.`);
      setTrackCode(created.code);
      setTrackedTicket(created);
      setTicketForm((current) => ({ ...initialTicket, categoryId: current.categoryId || ticketForm.categoryId }));
      notifySuccess(`Đã tạo ticket ${created.code} thành công.`, "Gửi yêu cầu thành công");
    } catch (error) {
      const message = error.message || "Không tạo được ticket.";
      setStatus(message);
      notifyError(message, "Tạo ticket thất bại");
    } finally {
      setLoading(false);
    }
  };

  const trackTicket = async (event) => {
    event.preventDefault();
    if (!trackCode.trim()) {
      const message = "Vui lòng nhập mã ticket để tra cứu.";
      setStatus(message);
      notifyWarning(message, "Thiếu mã ticket");
      return;
    }

    setLoading(true);
    setStatus("");

    try {
      const ticket = await supportApi.ticketByCode(trackCode.trim());
      setTrackedTicket(ticket);
      notifySuccess(`Đã tìm thấy ticket ${ticket.code}.`, "Tra cứu thành công");
    } catch (error) {
      setTrackedTicket(null);
      const message = error.message || "Không tìm thấy ticket.";
      setStatus(message);
      notifyError(message, "Tra cứu ticket thất bại");
    } finally {
      setLoading(false);
    }
  };

  const openCategoryTicket = (category) => {
    setTicketForm((current) => ({
      ...current,
      categoryId: String(category.id),
      subject: current.subject || `Hỗ trợ: ${category.name}`,
    }));
    notifyInfo(`Đã chọn danh mục ${category.name}.`, "Đã cập nhật danh mục");
  };

  return (
    <div className="support-page-wrapper">
      <div className="support-container">
        <div className="support-col-left">
          <form className="sp-card sp-form" onSubmit={submitTicket}>
            <div className="sp-card__header">
              <h2 className="sp-card__title">Tạo yêu cầu hỗ trợ</h2>
            </div>

            <div className="sp-form__grid">
              <div className="sp-input-group">
                <label>HỌ VÀ TÊN</label>
                <input type="text" value={ticketForm.requesterName} onChange={updateTicketField("requesterName")} />
              </div>
              <div className="sp-input-group">
                <label>EMAIL LIÊN HỆ</label>
                <input type="email" value={ticketForm.requesterEmail} onChange={updateTicketField("requesterEmail")} />
              </div>
              <div className="sp-input-group">
                <label>DANH MỤC</label>
                <select value={ticketForm.categoryId} onChange={updateTicketField("categoryId")} required>
                  {categories.map((category) => (
                    <option key={category.id} value={category.id}>{category.name}</option>
                  ))}
                </select>
              </div>
              <div className="sp-input-group">
                <label>MỨC ĐỘ ƯU TIÊN</label>
                <select value={ticketForm.priority} onChange={updateTicketField("priority")}>
                  <option value="LOW">Thấp</option>
                  <option value="MEDIUM">Bình thường</option>
                  <option value="HIGH">Cao</option>
                  <option value="URGENT">Khẩn cấp</option>
                </select>
              </div>
            </div>

            <div className="sp-input-group sp-mt-16">
              <label>TIÊU ĐỀ</label>
              <input type="text" value={ticketForm.subject} onChange={updateTicketField("subject")} required />
            </div>

            <div className="sp-input-group sp-mt-16">
              <label>MÔ TẢ CHI TIẾT</label>
              <textarea rows="4" value={ticketForm.description} onChange={updateTicketField("description")} required />
            </div>

            <button className="sp-btn-submit" disabled={loading || !ticketForm.categoryId}>
              {loading ? "Đang gửi..." : "Gửi yêu cầu hỗ trợ"}
            </button>
            {status && <p className="sp-upload-desc">{status}</p>}
          </form>

          <form className="sp-card sp-tracker" onSubmit={trackTicket}>
            <div className="sp-tracker__header">
              <div className="sp-card__header">
                <h2 className="sp-card__title">Theo dõi yêu cầu</h2>
              </div>
              <div className="sp-search-box">
                <input type="text" placeholder="Nhập mã ticket..." value={trackCode} onChange={(event) => setTrackCode(event.target.value)} />
              </div>
            </div>
            <button className="sp-btn-submit" type="submit" disabled={loading}>Tra cứu ticket</button>

            {trackedTicket && (
              <div className="sp-ticket">
                <div className="sp-ticket__info">
                  <span className="sp-ticket__id">Mã: {trackedTicket.code}</span>
                  <h3 className="sp-ticket__name">{trackedTicket.subject}</h3>
                  <p className="sp-upload-desc">{trackedTicket.description}</p>
                </div>
                <span className="sp-badge">{getStatusText(trackedTicket.status)}</span>
              </div>
            )}
          </form>
        </div>

        <div className="support-col-right">
          <div className="sp-quick-access">
            <div className="sp-card__header sp-mb-12">
              <h2 className="sp-card__title">Danh mục hỗ trợ</h2>
            </div>
            <div className="sp-qa-list">
              {categories.map((category) => (
                <button className="sp-qa-item" type="button" key={category.id} onClick={() => openCategoryTicket(category)}>
                  <div className="sp-qa-content">
                    <h4>{category.name}</h4>
                    <p>{category.description || category.defaultPriority}</p>
                  </div>
                </button>
              ))}
            </div>
          </div>

          <div className="sp-info-panel">
            <div className="sp-info-block">
              <h4 className="sp-info-title">THÔNG TIN XỬ LÝ</h4>
              <div className="sp-info-row"><span>Thời gian phản hồi dự kiến: <strong>24h</strong></span></div>
              <div className="sp-info-row"><a href="mailto:hotro.ai@tdmu.edu.vn">hotro.ai@tdmu.edu.vn</a></div>
              <div className="sp-info-row"><Link to={APP_ROUTES.contact}>Mở trang liên hệ hệ thống</Link></div>
              <div className="sp-info-row"><Link to={buildUrl(APP_ROUTES.faq, { q: ticketForm.subject || prefillQuery || 'hỗ trợ' })}>Tìm hướng dẫn liên quan trong FAQ</Link></div>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
};

export default SupportSectionConnected;
