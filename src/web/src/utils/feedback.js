const emit = (name, detail = {}) => {
  if (typeof window === "undefined") return;
  window.dispatchEvent(new CustomEvent(name, { detail }));
};

export const appNotify = ({ type = "info", title = "Thông báo", message = "", duration = 3200 } = {}) => {
  emit("tdmu:notify", {
    id: `${Date.now()}-${Math.random().toString(36).slice(2, 9)}`,
    type,
    title,
    message,
    duration,
  });
};

export const notifySuccess = (message, title = "Thành công", duration = 3200) => appNotify({ type: "success", title, message, duration });
export const notifyError = (message, title = "Có lỗi xảy ra", duration = 4000) => appNotify({ type: "error", title, message, duration });
export const notifyInfo = (message, title = "Thông báo", duration = 2600) => appNotify({ type: "info", title, message, duration });
export const notifyWarning = (message, title = "Lưu ý", duration = 3200) => appNotify({ type: "warning", title, message, duration });

export const appLoadingStart = (label = "Đang tải dữ liệu...") => {
  const key = `load-${Date.now()}-${Math.random().toString(36).slice(2, 9)}`;
  emit("tdmu:loading-start", { key, label });
  return key;
};

export const appLoadingEnd = (key) => {
  if (!key) return;
  emit("tdmu:loading-end", { key });
};
