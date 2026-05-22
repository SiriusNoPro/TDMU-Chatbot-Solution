export const APP_ROUTES = {
  home: "/",
  about: "/gioi-thieu",
  faq: "/faq-thu-tuc",
  map: "/ban-do-tim-duong",
  roomLookup: "/tra-cuu-phong-hoc",
  support: "/ho-tro",
  login: "/login",
  register: "/register",
  forgotPassword: "/forgot-password",
  privacy: "/chinh-sach-bao-mat",
  terms: "/dieu-khoan-su-dung",
  contact: "/lien-he",
  admissions: "/tuyen-sinh",
  notFound: "/khong-tim-thay",
  unavailable: "/khong-tim-thay",
};

export const buildUrl = (path, params = {}) => {
  const searchParams = new URLSearchParams();
  Object.entries(params).forEach(([key, value]) => {
    if (value !== undefined && value !== null && String(value).trim() !== "") {
      searchParams.set(key, String(value));
    }
  });

  const queryString = searchParams.toString();
  return queryString ? `${path}?${queryString}` : path;
};
