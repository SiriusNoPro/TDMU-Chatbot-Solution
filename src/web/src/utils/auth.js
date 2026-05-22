const TDMU_EMAIL_SUFFIXES = ["@tdmu.edu.vn", "@student.tdmu.edu.vn"];
const ADMIN_ROLE_CODES = ["ADMIN", "STAFF"];

export const getStoredAuth = () => {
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

export const clearStoredAuth = () => {
  if (typeof window === "undefined") return;
  window.localStorage.removeItem("tdmu_auth");
};

export const getStoredUser = () => getStoredAuth()?.user || null;
export const getStoredToken = () => getStoredAuth()?.token || null;

export const getStoredEmail = () => String(getStoredUser()?.email || "").trim().toLowerCase();

export const isTdmuEmail = (email) =>
  TDMU_EMAIL_SUFFIXES.some((suffix) => String(email || "").trim().toLowerCase().endsWith(suffix));

export const hasTdmuAccess = () => isTdmuEmail(getStoredEmail());

export const hasAdminAccess = () => {
  const user = getStoredUser();
  if (!user || !isTdmuEmail(user.email)) return false;
  return ADMIN_ROLE_CODES.includes(String(user.roleCode || "").trim().toUpperCase());
};
