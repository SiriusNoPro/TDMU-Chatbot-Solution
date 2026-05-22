const getStoredAuth = () => {
  if (typeof window === "undefined") return null;
  const raw = window.localStorage.getItem("tdmu_auth");
  if (!raw) return null;
  try {
    return JSON.parse(raw);
  } catch {
    window.localStorage.removeItem("tdmu_auth");
    return null;
  }
};

const getToken = () => getStoredAuth()?.token || null;
const getActorName = () => getStoredAuth()?.user?.displayName || getStoredAuth()?.user?.email || "Admin TDMU";
const getActorId = () => getStoredAuth()?.user?.id || null;

const gatewayRequest = async (path, options = {}) => {
  const token = getToken();
  const isFormData = typeof FormData !== "undefined" && options.body instanceof FormData;

  const response = await fetch(path, {
    ...options,
    headers: {
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...(isFormData || options.expectBlob ? {} : { "Content-Type": "application/json" }),
      ...(options.headers || {}),
    },
  });

  if (options.expectBlob) {
    if (!response.ok) {
      throw new Error(`Request failed: ${response.status}`);
    }

    return response.blob();
  }

  const contentType = response.headers.get("content-type") || "";
  const body = contentType.includes("application/json") ? await response.json() : await response.text();
  if (!response.ok) {
    const message = typeof body === "object" && body?.error
      ? body.error
      : typeof body === "string" && body.trim()
        ? body.trim()
        : `Request failed: ${response.status}`;
    throw new Error(message);
  }

  return body;
};


const normalizePage = (item) => ({
  ...item,
  summary: item?.summary || item?.markdown || item?.description || "",
});

const normalizeFaq = (item) => ({
  ...item,
  answer: item?.answer || item?.content || "",
});

const normalizeProcedure = (item) => ({
  ...item,
  description: item?.shortDescription || item?.detailSteps || item?.description || "",
});

const normalizeEntry = (item, fallback = {}) => ({
  ...item,
  sectionCode: item?.sectionCode || fallback.sectionCode || "",
  courseCode: item?.courseCode || fallback.courseCode || "",
  courseName: item?.courseName || fallback.courseName || "",
  semesterName: item?.semesterName || fallback.semesterName || "",
  dayOfWeek: item?.dayOfWeek ?? fallback.dayOfWeek ?? 1,
  startTime: item?.startTime || fallback.startTime || "07:00",
  endTime: item?.endTime || fallback.endTime || "09:00",
  roomIdFromMap: fallback.roomDisplayCode || item?.roomIdFromMap || "",
  startDate: item?.startDate || fallback.startDate || "",
  endDate: item?.endDate || fallback.endDate || "",
});

const normalizeTicket = (item, fallback = {}) => ({
  ...item,
  assignedUserName: fallback.assignedUserName || item?.assignedUserName || item?.actorName || item?.requesterName || "",
  internalNote: fallback.internalNote || item?.internalNote || "",
  lastReplyPreview: fallback.lastReplyPreview || item?.lastReplyPreview || "",
});

const normalizeFeedback = (item, fallback = {}) => ({
  ...item,
  adminResponse: fallback.adminResponse || item?.adminResponse || "",
  internalNote: fallback.internalNote || item?.internalNote || "",
});

const downloadBlob = (filename, blob) => {
  const url = window.URL.createObjectURL(blob);
  const anchor = window.document.createElement("a");
  anchor.href = url;
  anchor.download = filename;
  window.document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();
  window.URL.revokeObjectURL(url);
};

const toDateOnly = (value) => value ? String(value).slice(0, 10) : null;
const toTimeOnly = (value, fallback) => {
  const raw = String(value || fallback || "").trim();
  if (!raw) return fallback;

  if (/^\d{2}:\d{2}:\d{2}$/.test(raw)) return raw;
  if (/^\d{2}:\d{2}$/.test(raw)) return `${raw}:00`;

  const parsed = new Date(`1970-01-01T${raw}`);
  if (Number.isNaN(parsed.getTime())) return fallback;

  return parsed.toLocaleTimeString("en-GB", {
    hour12: false,
    hour: "2-digit",
    minute: "2-digit",
    second: "2-digit",
  });
};

const roomCodeToLong = (value) => {
  const raw = String(value || "").trim();
  if (!raw) return 0;
  if (/^\d+$/.test(raw)) return Number(raw);
  const digits = raw.replace(/\D+/g, "");
  return digits ? Number(digits.slice(0, 18)) : Math.abs([...raw].reduce((acc, ch) => ((acc * 31) + ch.charCodeAt(0)) % 1000000, 7));
};

const findMatch = (items, predicate) => (Array.isArray(items) ? items.find(predicate) : null);

const ensureSemester = async (semesterName) => {
  const semesters = await gatewayRequest("/api/schedule/semesters");
  const normalized = String(semesterName || "").trim().toLowerCase();
  const existing = findMatch(semesters, (item) => String(item.name || item.code || "").trim().toLowerCase() === normalized);
  if (existing) return existing;
  const now = new Date();
  const start = `${now.getFullYear()}-01-01`;
  const end = `${now.getFullYear()}-12-31`;
  return gatewayRequest("/api/schedule/semesters", {
    method: "POST",
    body: JSON.stringify({
      code: (semesterName || `HK-${now.getFullYear()}`).toUpperCase().replace(/\s+/g, "-"),
      name: semesterName || `Hoc ky ${now.getFullYear()}`,
      startDate: start,
      endDate: end,
      isCurrent: true,
      creatorIdFromAuth: getActorId(),
    }),
  });
};

const ensureCourse = async (courseCode, courseName) => {
  const courses = await gatewayRequest(`/api/schedule/courses?query=${encodeURIComponent(courseCode || courseName || "")}`);
  const normalizedCode = String(courseCode || "").trim().toLowerCase();
  const normalizedName = String(courseName || "").trim().toLowerCase();
  const existing = findMatch(courses, (item) =>
    String(item.code || "").trim().toLowerCase() === normalizedCode ||
    (normalizedName && String(item.name || "").trim().toLowerCase() === normalizedName));
  if (existing) return existing;
  return gatewayRequest("/api/schedule/courses", {
    method: "POST",
    body: JSON.stringify({
      code: courseCode || `COURSE-${Date.now()}`,
      name: courseName || courseCode || "Hoc phan moi",
      credits: 3,
      creatorIdFromAuth: getActorId(),
      active: true,
    }),
  });
};

const ensureClassSection = async (sectionCode, course, semester) => {
  const sections = await gatewayRequest(`/api/schedule/class-sections?semesterId=${encodeURIComponent(semester.id)}&courseId=${encodeURIComponent(course.id)}`);
  const normalized = String(sectionCode || "").trim().toLowerCase();
  const existing = findMatch(
    sections,
    (item) =>
      String(item.sectionCode || "").trim().toLowerCase() === normalized &&
      String(item.courseId || "") === String(course.id) &&
      String(item.semesterId || "") === String(semester.id),
  );
  if (existing) return existing;
  return gatewayRequest("/api/schedule/class-sections", {
    method: "POST",
    body: JSON.stringify({
      courseId: course.id,
      semesterId: semester.id,
      sectionCode: sectionCode || `${course.code}-01`,
      classCode: null,
      lecturerIdFromAuth: null,
      maxStudents: 60,
      creatorIdFromAuth: getActorId(),
      active: true,
    }),
  });
};

export const gatewayRouteMap = {
  sso: {
    providers: "/api/identity/sso/providers",
    start: "/api/identity/sso/start",
    callback: "/api/identity/sso/callback",
  },
  admin: {
    contentPages: "/api/content/admin/pages",
    faqs: "/api/content/admin/faqs",
    procedures: "/api/content/admin/procedures",
    mapNodes: "/api/map/admin/nodes",
    mapEdges: "/api/map/admin/edges",
    poiRooms: "/api/map/admin/poi-rooms",
    scheduleEntries: "/api/schedule/admin/entries",
    ticketWorkflow: "/api/support/admin/tickets",
    feedbackWorkflow: "/api/support/admin/feedbacks",
    reports: "/api/admin/reports",
    settings: "/api/admin/settings",
    chat: "/api/chat/messages",
  },
};

export const ssoGatewayApi = {
  routeMap: gatewayRouteMap.sso,
  providers: async () => gatewayRequest(gatewayRouteMap.sso.providers),
  startLogin: async (provider = "MICROSOFT") => {
    const normalized = String(provider || "MICROSOFT").toUpperCase();
    const profile = normalized === "GOOGLE_WORKSPACE"
      ? {
          email: "student.sso@tdmu.edu.vn",
          displayName: "SSO Student",
          externalId: `google-${Date.now()}`,
          roleCode: "STUDENT",
        }
      : {
          email: "staff.sso@tdmu.edu.vn",
          displayName: "SSO Staff",
          externalId: `entra-${Date.now()}`,
          roleCode: "STAFF",
        };
    return gatewayRequest("/api/identity/auth/sso", { method: "POST", body: JSON.stringify(profile) });
  },
  callback: async (provider, code) => ssoGatewayApi.startLogin(provider || code || "MICROSOFT"),
};

export const contentGatewayApi = {
  routeMap: {
    pages: gatewayRouteMap.admin.contentPages,
    faqs: gatewayRouteMap.admin.faqs,
    procedures: gatewayRouteMap.admin.procedures,
  },
  mergePages: (liveItems) => Array.isArray(liveItems) ? liveItems.map(normalizePage) : [],
  mergeFaqs: (liveItems) => Array.isArray(liveItems) ? liveItems.map(normalizeFaq) : [],
  mergeProcedures: (liveItems) => Array.isArray(liveItems) ? liveItems.map(normalizeProcedure) : [],
  savePage: async (payload) => {
    const body = {
      slug: payload.slug,
      title: payload.title,
      summary: payload.summary || "",
      markdown: payload.summary || "",
      group: payload.group || "student",
      visibility: payload.visibility || "PUBLIC",
      status: payload.status || "DRAFT",
      creatorIdFromAuth: getActorId(),
      approverIdFromAuth: getActorId(),
    };
    const saved = payload.id
      ? await gatewayRequest(`${gatewayRouteMap.admin.contentPages}/${payload.id}`, { method: "PUT", body: JSON.stringify(body) })
      : await gatewayRequest(gatewayRouteMap.admin.contentPages, { method: "POST", body: JSON.stringify(body) });
    if (String(payload.status || "").toUpperCase() === "PUBLISHED" && saved?.id) {
      await gatewayRequest(`${gatewayRouteMap.admin.contentPages}/${saved.id}/workflow`, {
        method: "POST",
        body: JSON.stringify({ action: "PUBLISH", approverIdFromAuth: getActorId(), note: "Published from admin UI" }),
      }).catch(() => null);
    }
    return normalizePage(saved);
  },
  deletePage: async (id) => gatewayRequest(`${gatewayRouteMap.admin.contentPages}/${id}`, { method: "DELETE" }),
  saveFaq: async (payload) => {
    const body = {
      categoryId: payload.categoryId || null,
      question: payload.question,
      answer: payload.answer,
      moduleCode: payload.moduleCode || "GENERAL",
      visibility: payload.visibility || "PUBLIC",
      sortOrder: payload.sortOrder || 0,
      creatorIdFromAuth: getActorId(),
      approverIdFromAuth: getActorId(),
    };
    const saved = payload.id
      ? await gatewayRequest(`${gatewayRouteMap.admin.faqs}/${payload.id}`, { method: "PUT", body: JSON.stringify(body) })
      : await gatewayRequest(gatewayRouteMap.admin.faqs, { method: "POST", body: JSON.stringify(body) });
    return normalizeFaq(saved);
  },
  deleteFaq: async (id) => gatewayRequest(`${gatewayRouteMap.admin.faqs}/${id}`, { method: "DELETE" }),
  saveProcedure: async (payload) => {
    const body = {
      categoryId: payload.categoryId || null,
      code: payload.code || null,
      name: payload.name,
      shortDescription: payload.description || null,
      detailSteps: payload.description || null,
      requiredDocuments: payload.requiredDocuments || null,
      handlingUnitId: payload.handlingUnitId || null,
      location: payload.location || null,
      onlineUrl: payload.onlineUrl || null,
      visibility: payload.visibility || "PUBLIC",
      creatorIdFromAuth: getActorId(),
      approverIdFromAuth: getActorId(),
    };
    const saved = payload.id
      ? await gatewayRequest(`${gatewayRouteMap.admin.procedures}/${payload.id}`, { method: "PUT", body: JSON.stringify(body) })
      : await gatewayRequest(gatewayRouteMap.admin.procedures, { method: "POST", body: JSON.stringify(body) });
    return normalizeProcedure(saved);
  },
  deleteProcedure: async (id) => gatewayRequest(`${gatewayRouteMap.admin.procedures}/${id}`, { method: "DELETE" }),
};

export const mapGatewayApi = {
  routeMap: {
    nodes: gatewayRouteMap.admin.mapNodes,
    edges: gatewayRouteMap.admin.mapEdges,
    poiRooms: gatewayRouteMap.admin.poiRooms,
  },
  mergeNodes: (liveItems) => Array.isArray(liveItems) ? liveItems : [],
  mergeEdges: (liveItems) => Array.isArray(liveItems) ? liveItems : [],
  saveNode: async (payload) => {
    const body = {
      id: payload.id,
      name: payload.name,
      type: payload.type,
      lat: Number(payload.lat) || 0,
      lng: Number(payload.lng) || 0,
      description: payload.description || null,
      isRoutable: payload.isRoutable !== false,
    };
    return payload.id
      ? gatewayRequest(`${gatewayRouteMap.admin.mapNodes}/${encodeURIComponent(payload.id)}`, { method: "PUT", body: JSON.stringify(body) })
      : gatewayRequest(gatewayRouteMap.admin.mapNodes, { method: "POST", body: JSON.stringify(body) });
  },
  deleteNode: async (id) => gatewayRequest(`${gatewayRouteMap.admin.mapNodes}/${encodeURIComponent(id)}`, { method: "DELETE" }),
  saveEdge: async (payload) => {
    const body = {
      id: payload.id || null,
      fromNodeId: payload.fromNodeId,
      toNodeId: payload.toNodeId,
      distanceMeters: Number(payload.distanceMeters) || Number(payload.weight) || 1,
      weight: Number(payload.weight) || Number(payload.distanceMeters) || 1,
      name: payload.name || null,
      type: payload.type || "WALKWAY",
      restricted: Boolean(payload.restricted),
      restrictionReason: payload.restrictionReason || null,
    };
    return payload.id
      ? gatewayRequest(`${gatewayRouteMap.admin.mapEdges}/${encodeURIComponent(payload.id)}`, { method: "PUT", body: JSON.stringify(body) })
      : gatewayRequest(gatewayRouteMap.admin.mapEdges, { method: "POST", body: JSON.stringify(body) });
  },
  deleteEdge: async (id) => gatewayRequest(`${gatewayRouteMap.admin.mapEdges}/${encodeURIComponent(id)}`, { method: "DELETE" }),
  savePoiRoom: async (payload) => mapGatewayApi.saveNode({
    id: payload.id,
    name: payload.name,
    type: payload.type || "ROOM",
    lat: Number(payload.lat) || 0,
    lng: Number(payload.lng) || 0,
    description: payload.description || null,
    isRoutable: true,
  }),
  deletePoiRoom: async (id) => mapGatewayApi.deleteNode(id),
};

export const scheduleGatewayApi = {
  routeMap: { entries: gatewayRouteMap.admin.scheduleEntries },
  mergeEntries: (liveItems) => Array.isArray(liveItems) ? liveItems.map((item) => normalizeEntry(item)) : [],
  saveEntry: async (payload) => {
    const semester = await ensureSemester(payload.semesterName);
    const course = await ensureCourse(payload.courseCode, payload.courseName);
    const section = await ensureClassSection(payload.sectionCode, course, semester);
    const body = {
      classSectionId: section.id,
      roomIdFromMap: roomCodeToLong(payload.roomIdFromMap),
      studyDate: null,
      dayOfWeek: Number(payload.dayOfWeek) || 1,
      startTime: toTimeOnly(payload.startTime, "07:00:00"),
      endTime: toTimeOnly(payload.endTime, "09:00:00"),
      startDate: toDateOnly(payload.startDate),
      endDate: toDateOnly(payload.endDate),
      note: payload.note || null,
      creatorIdFromAuth: getActorId(),
      active: true,
    };
    const saved = payload.id
      ? await gatewayRequest(`${gatewayRouteMap.admin.scheduleEntries}/${payload.id}`, { method: "PUT", body: JSON.stringify(body) })
      : await gatewayRequest(gatewayRouteMap.admin.scheduleEntries, { method: "POST", body: JSON.stringify(body) });
    return normalizeEntry(saved, {
      sectionCode: section.sectionCode || payload.sectionCode,
      courseCode: course.code || payload.courseCode,
      courseName: course.name || payload.courseName,
      semesterName: semester.name || payload.semesterName,
      roomDisplayCode: payload.roomIdFromMap,
      startDate: payload.startDate,
      endDate: payload.endDate,
    });
  },
  deleteEntry: async (id) => gatewayRequest(`${gatewayRouteMap.admin.scheduleEntries}/${id}`, { method: "DELETE" }),
};

export const supportGatewayApi = {
  routeMap: {
    tickets: gatewayRouteMap.admin.ticketWorkflow,
    feedbacks: gatewayRouteMap.admin.feedbackWorkflow,
  },
  mergeTickets: (liveItems) => Array.isArray(liveItems) ? liveItems : [],
  mergeFeedbacks: (liveItems) => Array.isArray(liveItems) ? liveItems : [],
  saveTicketWorkflow: async (payload) => {
    const ticketId = payload.id;
    const body = {
      status: payload.status || null,
      priority: payload.priority || null,
      assignedUserIdFromAuth: payload.assignedUserIdFromAuth || null,
      resolutionNote: payload.internalNote || null,
      statusReason: payload.internalNote || null,
      actorIdFromAuth: getActorId(),
      actorName: payload.assignedUserName || getActorName(),
    };
    const updated = await gatewayRequest(`${gatewayRouteMap.admin.ticketWorkflow}/${ticketId}/workflow`, { method: "PATCH", body: JSON.stringify(body) });
    if (payload.reply && String(payload.reply).trim()) {
      await gatewayRequest(`${gatewayRouteMap.admin.ticketWorkflow}/${ticketId}/replies`, {
        method: "POST",
        body: JSON.stringify({ content: payload.reply, actorIdFromAuth: getActorId(), actorName: payload.assignedUserName || getActorName() }),
      });
    }
    if (payload.internalNote && String(payload.internalNote).trim()) {
      await gatewayRequest(`${gatewayRouteMap.admin.ticketWorkflow}/${ticketId}/replies`, {
        method: "POST",
        body: JSON.stringify({ content: payload.internalNote, internalNote: true, actorIdFromAuth: getActorId(), actorName: getActorName() }),
      }).catch(() => null);
    }
    return normalizeTicket(updated, payload);
  },
  saveFeedbackWorkflow: async (payload) => {
    const feedbackId = payload.id;
    const updated = await gatewayRequest(`${gatewayRouteMap.admin.feedbackWorkflow}/${feedbackId}/workflow`, {
      method: "PATCH",
      body: JSON.stringify({
        status: payload.status || null,
        priority: payload.priority || null,
        adminNote: payload.internalNote || null,
        actorIdFromAuth: getActorId(),
        actorName: getActorName(),
      }),
    });
    if (payload.adminResponse && String(payload.adminResponse).trim()) {
      await gatewayRequest(`${gatewayRouteMap.admin.feedbackWorkflow}/${feedbackId}/replies`, {
        method: "POST",
        body: JSON.stringify({ content: payload.adminResponse, actorIdFromAuth: getActorId(), actorName: getActorName() }),
      });
    }
    return normalizeFeedback(updated, payload);
  },
};

export const reportsGatewayApi = {
  routeMap: gatewayRouteMap.admin.reports,
  getReports: async (filters) => gatewayRequest(`${gatewayRouteMap.admin.reports}?range=${encodeURIComponent(filters.range)}&module=${encodeURIComponent(filters.module)}&role=${encodeURIComponent(filters.role)}`),
  exportJson: async (filename, rows, filters = null) => {
    const blob = await gatewayRequest(`${gatewayRouteMap.admin.reports}/export/json`, { method: "POST", body: JSON.stringify({ filename, rows, ...filters }), expectBlob: true });
    downloadBlob(filename, blob);
    return true;
  },
  exportCsv: async (filename, rows, filters = null) => {
    const blob = await gatewayRequest(`${gatewayRouteMap.admin.reports}/export/csv`, { method: "POST", body: JSON.stringify({ filename, rows, ...filters }), expectBlob: true });
    downloadBlob(filename, blob);
    return true;
  },
  exportPdf: async (filename, rows, filters = null) => {
    const blob = await gatewayRequest(`${gatewayRouteMap.admin.reports}/export/pdf`, { method: "POST", body: JSON.stringify({ filename, rows, ...filters }), expectBlob: true });
    downloadBlob(filename, blob);
    return true;
  },
};

export const settingsGatewayApi = {
  routeMap: gatewayRouteMap.admin.settings,
  getSettings: async () => gatewayRequest(gatewayRouteMap.admin.settings),
  saveSettings: async (payload) => gatewayRequest(gatewayRouteMap.admin.settings, { method: "PUT", body: JSON.stringify(payload) }),
  restoreDefaults: async () => gatewayRequest(`${gatewayRouteMap.admin.settings}/restore-defaults`, { method: "POST" }),
  testIntegration: async (integrationId) => gatewayRequest(`${gatewayRouteMap.admin.settings}/integrations/${encodeURIComponent(integrationId)}/test`, { method: "POST" }),
};

export const chatGatewayApi = {
  routeMap: gatewayRouteMap.admin.chat,
  quickReplies: async (audience = "public") => gatewayRequest(`/api/chat/quick-replies?audience=${encodeURIComponent(audience)}`),
  sendMessage: async ({ message, audience = "public" }) => gatewayRequest(gatewayRouteMap.admin.chat, {
    method: "POST",
    body: JSON.stringify({ message, audience }),
  }),
};
