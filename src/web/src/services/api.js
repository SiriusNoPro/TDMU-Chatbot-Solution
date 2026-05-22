import { appLoadingEnd, appLoadingStart } from "../utils/feedback";

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || "";
const MAP_API_BASE_URL = import.meta.env.VITE_MAP_API_BASE_URL || "";
const CHATBOT_PREDICTION_URL = import.meta.env.VITE_CHATBOT_PREDICTION_URL || "http://localhost:3000/api/v1/prediction/8454ee90-7a3b-46b7-9aa1-fe7cc433af52";
const CHATBOT_FALLBACK_ENABLED = import.meta.env.VITE_CHATBOT_FALLBACK_ENABLED !== "false";

const getApiLoadingLabel = (method = "GET") => {
  const value = String(method || "GET").toUpperCase();
  if (value === "POST") return "Đang gửi dữ liệu...";
  if (value === "PUT" || value === "PATCH") return "Đang cập nhật dữ liệu...";
  if (value === "DELETE") return "Đang xóa dữ liệu...";
  return "Đang tải dữ liệu...";
};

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

const getAuthToken = () => getStoredAuth()?.token || null;

async function requestWithBase(baseUrl, path, options = {}) {
  const loadingKey = appLoadingStart(getApiLoadingLabel(options.method));

  try {
    const token = getAuthToken();
    const isFormData = typeof FormData !== "undefined" && options.body instanceof FormData;
    const headers = {
      ...(isFormData ? {} : { "Content-Type": "application/json" }),
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...(options.headers || {}),
    };

    const response = await fetch(`${baseUrl}${path}`, {
      ...options,
      headers,
    });

    const contentType = response.headers.get("content-type") || "";
    const isJson = contentType.includes("application/json");
    const isBlob = options.expectBlob === true;
    const body = isBlob ? await response.blob() : isJson ? await response.json() : await response.text();

    if (!response.ok) {
      const message = typeof body === "object" && !(body instanceof Blob) && body?.error
        ? body.error
        : typeof body === "string" && body.trim()
          ? body.trim()
          : `Request failed: ${response.status}`;
      throw new Error(message);
    }

    return body;
  } finally {
    appLoadingEnd(loadingKey);
  }
}

const apiRequest = (path, options = {}) => requestWithBase(API_BASE_URL, path, options);
const mapRequest = (path, options = {}) => requestWithBase(MAP_API_BASE_URL || API_BASE_URL, path, options);

const qs = (params) => {
  const query = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== "") {
      query.set(key, value);
    }
  });
  const value = query.toString();
  return value ? `?${value}` : "";
};

export const api = {
  get: (path) => apiRequest(path),
  post: (path, body, options = {}) => apiRequest(path, { method: "POST", body: options.rawBody ? body : JSON.stringify(body), ...options }),
  put: (path, body, options = {}) => apiRequest(path, { method: "PUT", body: options.rawBody ? body : JSON.stringify(body), ...options }),
  patch: (path, body, options = {}) => apiRequest(path, { method: "PATCH", body: options.rawBody ? body : JSON.stringify(body), ...options }),
  delete: (path) => apiRequest(path, { method: "DELETE" }),
  postBlob: (path, body) => apiRequest(path, { method: "POST", body: JSON.stringify(body), expectBlob: true }),
};

export const identityApi = {
  login: (payload) => api.post("/api/identity/auth/login", payload),
  register: (payload) => api.post("/api/identity/auth/register", payload),
  sso: (payload) => api.post("/api/identity/auth/sso", payload),
  googleLogin: (payload) => api.post("/api/identity/auth/google", payload),
  forgotPassword: (payload) => api.post("/api/identity/auth/forgot-password", payload),
  resetPassword: (payload) => api.post("/api/identity/auth/reset-password", payload),
  logout: (payload = {}) => api.post("/api/identity/auth/logout", payload),
  me: () => api.get("/api/identity/auth/me"),
  validate: () => api.get("/api/identity/auth/validate"),
  users: () => api.get("/api/identity/access-control/users"),
  roles: () => api.get("/api/identity/access-control/roles"),
  permissions: () => api.get("/api/identity/access-control/permissions"),
  rolePermissions: () => api.get("/api/identity/access-control/role-permissions"),
  updateUserRole: (userId, roleCode) => api.patch(`/api/identity/access-control/users/${userId}/role`, { roleCode }),
};

export const contentApi = {
  pages: (params = {}) => api.get(`/api/content/admin/pages${qs(params)}`),
  publicPages: (params = {}) => api.get(`/api/content/pages${qs(params)}`),
  adminOrganizations: () => api.get("/api/content/admin/organizations"),
  faqs: (params = {}) => api.get(`/api/content/faqs${qs(params)}`),
  adminFaqs: (params = {}) => api.get(`/api/content/admin/faqs${qs(params)}`),
  faqCategories: () => api.get("/api/content/faq/categories"),
  procedures: (params = {}) => api.get(`/api/content/procedures${qs(params)}`),
  adminProcedures: (params = {}) => api.get(`/api/content/admin/procedures${qs(params)}`),
  procedureCategories: () => api.get("/api/content/procedure/categories"),
  admissionChecklists: () => api.get("/api/content/admissions/checklists"),
  admissionSteps: (params = {}) => api.get(`/api/content/admissions/steps${qs(params)}`),
  admissionSchedules: () => api.get("/api/content/admissions/schedules"),
  tuitionPolicies: () => api.get("/api/content/tuition-policies"),
  paymentMethods: () => api.get("/api/content/payment-methods"),
  organizations: () => api.get("/api/content/organizations"),
};

export const mapApi = {
  dataset: () => mapRequest("/api/map/dataset"),
  campus: () => mapRequest("/api/map/campus"),
  nodes: () => mapRequest("/api/map/nodes"),
  edges: () => mapRequest("/api/map/edges"),
  route: (start, end, algorithm, allowRestricted = false) => mapRequest(`/api/map/route${qs({ start, end, algorithm, allowRestricted })}`),
};

const stripVietnameseMarks = (value) => String(value || "")
  .normalize("NFD")
  .replace(/[\u0300-\u036f]/g, "")
  .replace(/đ/g, "d")
  .replace(/Đ/g, "D");

const normalizeSearchText = (value) => stripVietnameseMarks(value).toLowerCase().replace(/[^a-z0-9]+/g, " ").trim();
const compactSearchText = (value) => normalizeSearchText(value).replace(/\s+/g, "");

const ROUTABLE_INTENTS = [
  {
    keywords: [
      "hoan nvqs",
      "tam hoan nvqs",
      "hoan nghia vu",
      "tam hoan nghia vu",
      "giay hoan",
      "giay tam hoan",
      "nghia vu quan su",
      "nvqs",
    ],
    targetNames: ["Ban chăm sóc hỗ trợ người học", "Ban cham soc ho tro nguoi hoc", "Phòng Chăm sóc và Hỗ trợ người học"],
    reply: "Bạn có thể liên hệ với Phòng Ban hỗ trợ chăm sóc người học để xin giấy tạm hoãn nghĩa vụ quân sự tại Trường Đại học Thủ Dầu Một.",
    answerLocallyFirst: true,
  },
  { keywords: ["vien cong nghe so", "cong nghe so"], targetNames: ["Viện Công nghệ số", "Vien Cong nghe so"] },
  { keywords: ["thu vien", "hoc lieu"], targetNames: ["Thư viện", "Thu vien"] },
  { keywords: ["tu hoc", "khu tu hoc", "khong gian tu hoc"], targetNames: ["Không gian tự học", "Khong gian tu hoc"] },
];

let cachedMapNodesPromise = null;

const getMapNodesForChat = async () => {
  if (!cachedMapNodesPromise) {
    cachedMapNodesPromise = mapApi.nodes().catch(() => []);
  }
  return cachedMapNodesPromise;
};

const findLocalFirstIntent = (question) => {
  const haystack = normalizeSearchText(question);
  return ROUTABLE_INTENTS.find((item) => (
    item.answerLocallyFirst
    && item.keywords.some((keyword) => haystack.includes(normalizeSearchText(keyword)))
  ));
};

const scoreNodeMatch = (node, targetName) => {
  const target = normalizeSearchText(targetName);
  const name = normalizeSearchText(node?.name);
  const id = normalizeSearchText(node?.id);
  const description = normalizeSearchText(node?.description);
  const compactTarget = compactSearchText(targetName);
  const compactName = compactSearchText(node?.name);
  const compactId = compactSearchText(node?.id);
  if (!target) return 0;
  if (name === target || id === target) return 100;
  if (compactTarget && (compactName === compactTarget || compactId === compactTarget)) return 100;
  if (name.includes(target) || target.includes(name)) return 80;
  if (compactTarget && (compactName.includes(compactTarget) || compactId.includes(compactTarget))) return 85;
  if (description.includes(target)) return 40;
  return 0;
};

const extractRoomCodes = (value) => {
  const text = String(value || "").toUpperCase();
  const matches = text.match(/\b[A-Z]{1,3}\s*[-.]?\s*\d{1,2}\s*[-.]?\s*\d{2,4}\b/g) || [];
  return [...new Set(matches.map((item) => item.replace(/\s+/g, "").replace(/-/g, ".").trim()))];
};

const findBestMapNode = async (targetNames) => {
  const nodes = await getMapNodesForChat();
  let best = null;
  for (const node of Array.isArray(nodes) ? nodes : []) {
    for (const targetName of targetNames) {
      const score = scoreNodeMatch(node, targetName);
      if (score > 0 && (!best || score > best.score)) {
        best = { node, score };
      }
    }
  }
  return best?.node || null;
};

const detectNavigationIntent = async (question, reply = "") => {
  const haystack = normalizeSearchText(`${question} ${reply}`);
  const intent = ROUTABLE_INTENTS.find((item) => item.keywords.some((keyword) => haystack.includes(normalizeSearchText(keyword))));
  if (!intent) {
    const nodes = await getMapNodesForChat();
    const directNode = (Array.isArray(nodes) ? nodes : [])
      .map((node) => ({
        node,
        normalizedName: normalizeSearchText(node?.name),
        normalizedId: normalizeSearchText(node?.id),
        compactName: compactSearchText(node?.name),
        compactId: compactSearchText(node?.id),
      }))
      .filter((item) => item.normalizedName || item.normalizedId)
      .find((item) => (
        item.normalizedName.length >= 3 && haystack.includes(item.normalizedName)
      ) || (
        item.normalizedId.length >= 3 && haystack.includes(item.normalizedId)
      ) || (
        item.compactName.length >= 3 && compactSearchText(`${question} ${reply}`).includes(item.compactName)
      ) || (
        item.compactId.length >= 3 && compactSearchText(`${question} ${reply}`).includes(item.compactId)
      ));
    const roomCode = extractRoomCodes(`${question} ${reply}`)[0];
    const roomNode = roomCode ? await findBestMapNode([roomCode, roomCode.replace(/\./g, "-"), roomCode.replace(/\./g, "")]) : null;
    const matchedNode = directNode?.node || roomNode;
    if (!matchedNode) return null;
    return {
      nodeId: matchedNode.id,
      name: matchedNode.name || matchedNode.id,
      prompt: `Bạn có muốn tìm đường đến ${matchedNode.name || matchedNode.id} không?`,
    };
  }

  const node = await findBestMapNode(intent.targetNames);
  if (!node) return null;
  return {
    nodeId: node.id,
    name: node.name || intent.targetNames[0],
    prompt: `Bạn có muốn tìm đường đến ${node.name || intent.targetNames[0]} không?`,
    fallbackReply: intent.reply,
  };
};

const buildLocalChatbotReply = async (question) => {
  const target = await detectNavigationIntent(question);
  if (target) {
    return {
      raw: null,
      reply: `${target.fallbackReply || `Bạn cần đến ${target.name}.`} Bạn có muốn tìm đường đến đó không?`,
      navigationTarget: target,
      source: "local-map-fallback",
    };
  }

  const localIntent = findLocalFirstIntent(question);
  if (localIntent?.reply) {
    return {
      raw: null,
      reply: localIntent.reply,
      navigationTarget: null,
      source: "local-knowledge",
    };
  }

  return {
    raw: null,
    reply: "Hiện tại tôi chưa kết nối được Flowise, nhưng vẫn có thể hỗ trợ nhận diện địa điểm trên bản đồ nếu câu hỏi có tên phòng ban, thư viện, khu tự học hoặc phòng chức năng.",
    source: "local-map-fallback",
  };
};

export const scheduleApi = {
  stats: () => api.get("/api/schedule/stats"),
  semesters: () => api.get("/api/schedule/semesters"),
  courses: (params = {}) => api.get(`/api/schedule/courses${qs(params)}`),
  classSections: (params = {}) => api.get(`/api/schedule/class-sections${qs(params)}`),
  entries: (params = {}) => api.get(`/api/schedule/entries${qs(params)}`),
  roomStatuses: (params = {}) => api.get(`/api/schedule/room-statuses${qs(params)}`),
  conflicts: (params = {}) => api.get(`/api/schedule/conflicts${qs(params)}`),
};

export const supportApi = {
  categories: (includeInactive = false) => api.get(`/api/support/categories${qs({ includeInactive })}`),
  ticketStats: () => api.get("/api/support/tickets/stats"),
  tickets: (params = {}) => api.get(`/api/support/tickets${qs(params)}`),
  ticketByCode: (code) => api.get(`/api/support/tickets/by-code/${encodeURIComponent(code)}`),
  createTicket: (payload) => api.post("/api/support/tickets", payload),
  messages: (ticketId, includeInternal = false) => api.get(`/api/support/tickets/${ticketId}/messages${qs({ includeInternal })}`),
  createMessage: (ticketId, payload) => api.post(`/api/support/tickets/${ticketId}/messages`, payload),
  feedbackStats: () => api.get("/api/support/feedbacks/stats"),
  feedbacks: (params = {}) => api.get(`/api/support/feedbacks${qs(params)}`),
  createFeedback: (payload) => api.post("/api/support/feedbacks", payload),
  feedbackLogs: (feedbackId) => api.get(`/api/support/feedbacks/${feedbackId}/logs`),
};

const normalizeChatbotReply = (payload) => {
  if (typeof payload === "string" && payload.trim()) return payload.trim();
  if (!payload || typeof payload !== "object") return "";

  const directReply = [
    payload.text,
    payload.response,
    payload.reply,
    payload.message,
    payload.answer,
    payload.output,
  ].find((value) => typeof value === "string" && value.trim());
  if (directReply) return directReply.trim();

  if (Array.isArray(payload.messages)) {
    const latestMessage = [...payload.messages].reverse().find((item) => typeof item?.content === "string" && item.content.trim());
    if (latestMessage) return latestMessage.content.trim();
  }

  return "";
};

export const chatbotApi = {
  query: async (question, overrides = {}) => {
    const trimmedQuestion = String(question || "").trim();
    if (!trimmedQuestion) {
      throw new Error("Vui lòng nhập câu hỏi.");
    }

    const localFirstIntent = findLocalFirstIntent(trimmedQuestion);
    if (localFirstIntent?.reply) {
      const navigationTarget = await detectNavigationIntent(trimmedQuestion, localFirstIntent.reply);
      return {
        raw: null,
        reply: localFirstIntent.reply,
        navigationTarget,
        source: "local-knowledge",
      };
    }

    try {
      const response = await fetch(CHATBOT_PREDICTION_URL, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          ...(overrides.headers || {}),
        },
        body: JSON.stringify({
          question: trimmedQuestion,
          ...(overrides.body || {}),
        }),
      });

      const contentType = response.headers.get("content-type") || "";
      const body = contentType.includes("application/json") ? await response.json() : await response.text();

      if (!response.ok) {
        const message = typeof body === "object" && body?.error
          ? body.error
          : typeof body === "string" && body.trim()
            ? body.trim()
            : `Chatbot request failed: ${response.status}`;
        throw new Error(message);
      }

      const reply = normalizeChatbotReply(body);
      const navigationTarget = await detectNavigationIntent(trimmedQuestion, reply);
      return {
        raw: body,
        reply: reply || "Hệ thống đã tiếp nhận câu hỏi của bạn.",
        navigationTarget,
        source: "flowise",
      };
    } catch (error) {
      if (CHATBOT_FALLBACK_ENABLED) {
        return buildLocalChatbotReply(trimmedQuestion);
      }

      throw error;
    }
  },
};
