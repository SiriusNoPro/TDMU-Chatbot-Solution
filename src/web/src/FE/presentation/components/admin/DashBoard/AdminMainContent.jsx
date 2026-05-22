import React, { useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import { contentApi, scheduleApi, supportApi, mapApi, identityApi } from "../../../../../services/api";
import { notifyError, notifyInfo } from "../../../../../utils/feedback";
import "../AdminWorkspace.css";

const safeValue = (result, fallback) => (result.status === "fulfilled" ? result.value : fallback);
const countBy = (items, predicate) => Array.isArray(items) ? items.filter(predicate).length : 0;
const toArray = (value) => Array.isArray(value) ? value : [];

const quickLinks = [
  { to: "/admin/content-management", title: "Content", desc: "Quản trị trang, FAQ và thủ tục" },
  { to: "/admin/maps-and-pathways-management", title: "Maps", desc: "Node, edge và dataset route" },
  { to: "/admin/poi-and-rooms-management", title: "POI & Rooms", desc: "Phòng học, điểm đến và tra cứu" },
  { to: "/admin/permissions", title: "Permissions", desc: "Người dùng, role và permission" },
];

function AdminMainContent() {
  const [loading, setLoading] = useState(true);
  const [status, setStatus] = useState("");
  const [data, setData] = useState({
    pages: [],
    faqs: [],
    procedures: [],
    roomStatuses: [],
    conflicts: [],
    nodes: [],
    edges: [],
    tickets: [],
    feedbacks: [],
    users: [],
    failures: [],
  });

  useEffect(() => {
    let mounted = true;

    const load = async () => {
      setLoading(true);
      try {
        const tasks = await Promise.allSettled([
          contentApi.pages({ status: "DRAFT" }),
          contentApi.adminFaqs({}),
          contentApi.adminProcedures({}),
          scheduleApi.roomStatuses(),
          scheduleApi.conflicts(),
          mapApi.nodes(),
          mapApi.edges(),
          supportApi.tickets(),
          supportApi.feedbacks(),
          identityApi.users(),
        ]);

        if (!mounted) return;

        const [pagesR, faqsR, proceduresR, roomR, conflictsR, nodesR, edgesR, ticketsR, feedbacksR, usersR] = tasks;
        const failures = [
          ["content.pages", pagesR],
          ["content.faqs", faqsR],
          ["content.procedures", proceduresR],
          ["schedule.roomStatuses", roomR],
          ["schedule.conflicts", conflictsR],
          ["map.nodes", nodesR],
          ["map.edges", edgesR],
          ["support.tickets", ticketsR],
          ["support.feedbacks", feedbacksR],
          ["identity.users", usersR],
        ]
          .filter(([, result]) => result.status === "rejected")
          .map(([key, result]) => ({ key, message: result.reason?.message || "Request failed" }));

        setData({
          pages: toArray(safeValue(pagesR, [])),
          faqs: toArray(safeValue(faqsR, [])),
          procedures: toArray(safeValue(proceduresR, [])),
          roomStatuses: toArray(safeValue(roomR, [])),
          conflicts: toArray(safeValue(conflictsR, [])),
          nodes: toArray(safeValue(nodesR, [])),
          edges: toArray(safeValue(edgesR, [])),
          tickets: toArray(safeValue(ticketsR, [])),
          feedbacks: toArray(safeValue(feedbacksR, [])),
          users: toArray(safeValue(usersR, [])),
          failures,
        });

        setStatus(failures.length ? `Một số dịch vụ chưa sẵn sàng: ${failures.map((item) => item.key).join(", ")}` : "");
        notifyInfo(`Dashboard đã đồng bộ ${10 - failures.length}/10 nguồn dữ liệu.`, "Bảng điều khiển admin");
      } catch (error) {
        if (!mounted) return;
        const message = error.message || "Không tải được dashboard.";
        setStatus(message);
        notifyError(message, "Dashboard lỗi tải dữ liệu");
      } finally {
        if (mounted) setLoading(false);
      }
    };

    load();
    return () => {
      mounted = false;
    };
  }, []);

  const stats = useMemo(() => {
    const draftPages = countBy(data.pages, (item) => String(item.status || "").toUpperCase() === "DRAFT");
    const busyRooms = countBy(data.roomStatuses, (item) => ["BUSY", "OCCUPIED"].includes(String(item.status || "").toUpperCase()));
    const activeUsers = countBy(data.users, (item) => item.active !== false);
    const openTickets = countBy(data.tickets, (item) => ["OPEN", "IN_PROGRESS", "PENDING"].includes(String(item.status || "").toUpperCase()));

    return [
      { label: "Nội dung chờ xử lý", value: draftPages, meta: `${data.faqs.length} FAQ • ${data.procedures.length} thủ tục` },
      { label: "Phòng đang bận", value: busyRooms, meta: `${data.roomStatuses.length} trạng thái phòng` },
      { label: "Tuyến route", value: data.edges.length, meta: `${data.nodes.length} node đang đồng bộ` },
      { label: "Yêu cầu mở", value: openTickets, meta: `${data.feedbacks.length} phản hồi người dùng` },
      { label: "Người dùng active", value: activeUsers, meta: `${data.users.length} tài khoản toàn hệ thống` },
      { label: "Cảnh báo hệ thống", value: data.failures.length + data.conflicts.length, meta: `${data.failures.length} dịch vụ lỗi • ${data.conflicts.length} conflict` },
    ];
  }, [data]);

  const serviceCards = useMemo(() => ([
    { label: "Content service", ok: !data.failures.some((item) => item.key.startsWith("content")), detail: `${data.pages.length} pages • ${data.faqs.length} FAQ` },
    { label: "Schedule service", ok: !data.failures.some((item) => item.key.startsWith("schedule")), detail: `${data.roomStatuses.length} rooms • ${data.conflicts.length} conflict` },
    { label: "Map service", ok: !data.failures.some((item) => item.key.startsWith("map")), detail: `${data.nodes.length} node • ${data.edges.length} edge` },
    { label: "Support service", ok: !data.failures.some((item) => item.key.startsWith("support")), detail: `${data.tickets.length} tickets • ${data.feedbacks.length} feedbacks` },
    { label: "Identity service", ok: !data.failures.some((item) => item.key.startsWith("identity")), detail: `${data.users.length} users` },
  ]), [data]);

  const queueItems = useMemo(() => {
    const drafts = data.pages.slice(0, 3).map((item) => ({
      title: item.title || item.slug || item.id,
      subtitle: `${item.group || "content"} • ${item.visibility || "PUBLIC"}`,
      tone: "orange",
      pill: item.status || "DRAFT",
    }));
    const tickets = data.tickets.slice(0, 3).map((item) => ({
      title: item.subject || item.code || item.id,
      subtitle: `${item.code || "ticket"} • ${item.requesterName || item.createdByName || "Người dùng"}`,
      tone: String(item.priority || "").toUpperCase() === "URGENT" ? "red" : "purple",
      pill: item.status || "OPEN",
    }));
    return [...drafts, ...tickets].slice(0, 6);
  }, [data.pages, data.tickets]);

  const alertItems = useMemo(() => {
    const serviceAlerts = data.failures.map((item) => ({
      title: `Dịch vụ lỗi: ${item.key}`,
      subtitle: item.message,
      tone: "red",
    }));
    const conflictAlerts = data.conflicts.slice(0, 4).map((item) => ({
      title: item.roomDisplayCode || item.roomIdFromMap || item.id || "Xung đột lịch",
      subtitle: item.reason || item.message || item.note || "Phát hiện conflict cần kiểm tra",
      tone: "orange",
    }));
    return [...serviceAlerts, ...conflictAlerts].slice(0, 6);
  }, [data.failures, data.conflicts]);

  return (
    <div className="admin-workspace">
      <section className="admin-workspace__hero">
        <div className="admin-workspace__heading">
          <div className="admin-workspace__eyebrow">Control Center</div>
          <h1 className="admin-workspace__title">Dashboard quản trị</h1>
          <p className="admin-workspace__subtitle">
            Dashboard đã được viết lại để không còn sập toàn trang khi một service lỗi. Mọi nguồn dữ liệu được nạp theo kiểu an toàn,
            có trạng thái từng dịch vụ và hàng đợi công việc rõ ràng hơn.
          </p>
        </div>
        <div className="admin-workspace__actions">
          <Link className="admin-btn admin-btn--ghost" to="/admin/reports">Xem báo cáo</Link>
          <Link className="admin-btn admin-btn--primary" to="/admin/content-management">Mở khu tác nghiệp</Link>
        </div>
      </section>

      {status && <div className="admin-alert">{status}</div>}

      <section className="admin-stats admin-stats--wide">
        {stats.map((item) => (
          <div className="admin-stat" key={item.label}>
            <div className="admin-stat__label">{item.label}</div>
            <div className="admin-stat__value">{loading ? "…" : item.value}</div>
            <div className="admin-stat__meta">{item.meta}</div>
          </div>
        ))}
      </section>

      <section className="admin-quick-grid" style={{ marginBottom: 18 }}>
        {quickLinks.map((item) => (
          <Link key={item.to} to={item.to} className="admin-quick-card">
            <div>
              <div className="admin-row-title">{item.title}</div>
              <div className="admin-row-subtitle">{item.desc}</div>
            </div>
            <span className="admin-pill admin-pill--purple">Mở nhanh</span>
          </Link>
        ))}
      </section>

      <section className="admin-grid">
        <div className="admin-card admin-card--pad">
          <div className="admin-card__title" style={{ marginBottom: 12 }}>Tình trạng dịch vụ</div>
          <div className="admin-stack">
            {serviceCards.map((item) => (
              <div className="admin-mini-item" key={item.label}>
                <div>
                  <h4>{item.label}</h4>
                  <p className="admin-muted">{item.detail}</p>
                </div>
                <span className={`admin-pill admin-pill--${item.ok ? "green" : "red"}`}>{item.ok ? "Ổn định" : "Lỗi"}</span>
              </div>
            ))}
          </div>
        </div>

        <div className="admin-detail">
          <div className="admin-card admin-card--pad admin-card--soft">
            <div className="admin-workspace__eyebrow">Work queue</div>
            <h2 className="admin-card__title" style={{ marginBottom: 10 }}>Hàng đợi cần chú ý</h2>
            <div className="admin-mini-list">
              {queueItems.map((item, index) => (
                <div className="admin-mini-item" key={`${item.title}-${index}`}>
                  <div>
                    <h4>{item.title}</h4>
                    <p className="admin-muted">{item.subtitle}</p>
                  </div>
                  <span className={`admin-pill admin-pill--${item.tone}`}>{item.pill}</span>
                </div>
              ))}
              {!queueItems.length && <div className="admin-empty" style={{ paddingInline: 0 }}>Chưa có công việc tồn đọng.</div>}
            </div>
          </div>

          <div className="admin-card admin-card--pad">
            <div className="admin-card__title" style={{ marginBottom: 12 }}>Cảnh báo mới nhất</div>
            <div className="admin-mini-list">
              {alertItems.map((item, index) => (
                <div className="admin-mini-item" key={`${item.title}-${index}`}>
                  <div>
                    <h4>{item.title}</h4>
                    <p className="admin-muted">{item.subtitle}</p>
                  </div>
                  <span className={`admin-pill admin-pill--${item.tone}`}>{item.tone === "red" ? "Critical" : "Review"}</span>
                </div>
              ))}
              {!alertItems.length && <div className="admin-empty" style={{ paddingInline: 0 }}>Không có cảnh báo đáng chú ý.</div>}
            </div>
          </div>
        </div>
      </section>
    </div>
  );
}

export default AdminMainContent;
