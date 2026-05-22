import { APP_ROUTES, buildUrl } from "./appRoutes";

const roomPattern = /^[a-z]+\d*[.-]?\d+[a-z0-9.-]*$/i;
const buildingPattern = /\b([a-z]\d|toa\s+[a-z]\d|t[aò]a\s+[a-z]\d|block\s+[a-z]\d)\b/i;
const supportPattern = /(h[oỗ]\s*tr[oợ]|l[ỗo]i|bug|ticket|li[eê]n\s*h[eệ]|t[aà]i\s*kho[aả]n|m[aậ]t\s*kh[aẩ]u)/i;
const classPattern = /(l[ớo]p|section|hp\b|m[aã]\s*l[ớo]p)/i;
const coursePattern = /(m[oô]n|h[ọo]c\s*ph[ầa]n|course|m[aã]\s*m[oô]n)/i;

export const detectRoomLookupMode = (keyword = "") => {
  const value = String(keyword || "").trim();
  if (!value) return "all";
  if (roomPattern.test(value)) return "room";
  if (classPattern.test(value)) return "class";
  if (coursePattern.test(value)) return "course";
  if (buildingPattern.test(value)) return "building";
  return "all";
};

export const resolveQuickSearchUrl = (keyword = "") => {
  const value = String(keyword || "").trim();
  if (!value) return APP_ROUTES.faq;
  if (roomPattern.test(value) || classPattern.test(value) || coursePattern.test(value) || buildingPattern.test(value)) {
    return buildUrl(APP_ROUTES.roomLookup, { q: value, mode: detectRoomLookupMode(value) });
  }
  if (supportPattern.test(value)) {
    return buildUrl(APP_ROUTES.support, { q: value });
  }
  return buildUrl(APP_ROUTES.faq, { q: value });
};

export const buildSupportPrefillUrl = (message = "", extra = {}) => buildUrl(APP_ROUTES.support, {
  q: String(message || "").trim(),
  ...extra,
});
