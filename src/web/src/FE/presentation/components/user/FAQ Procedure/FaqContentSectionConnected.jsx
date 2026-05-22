/* eslint-disable react-hooks/set-state-in-effect */
import React, { useEffect, useMemo, useState } from "react";
import {
  BookOpen,
  ChevronDown,
  ChevronLeft,
  ChevronRight,
  ExternalLink,
  FileText,
  GraduationCap,
  Search,
  Wallet,
  X,
} from "lucide-react";
import { contentApi } from "../../../../../services/api";
import { notifyError, notifyInfo } from "../../../../../utils/feedback";
import "./FaqContentSection.css";

const PAGE_SIZE = 6;
const PREVIEW_LIMIT = 240;
const MAX_VISIBLE_PAGES = 5;
const CONTENT_SECTION_ID = "faq-content-section";
const FAQ_SEARCH_EVENT = "tdmu:faq-search-change";

const TAB_META = {
  faq: { label: "FAQ Chung", icon: BookOpen, empty: "Chưa có câu hỏi phù hợp." },
  procedure: { label: "Thủ Tục Sinh Viên", icon: FileText, empty: "Chưa có thủ tục phù hợp." },
  admission: { label: "Nhập Học", icon: GraduationCap, empty: "Chưa có bước nhập học phù hợp." },
  tuition: { label: "Học Phí", icon: Wallet, empty: "Chưa có chính sách học phí phù hợp." },
};

const normalize = (value) => String(value || "").replace(/\s+/g, " ").trim();
const normalizeSearchValue = (value) =>
  normalize(value)
    .toLocaleLowerCase("vi-VN")
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "");

const VIETNAMESE_LABEL_MAP = new Map([
  ["tat ca", "Tất cả"],
  ["co cau to chuc", "Cơ cấu tổ chức"],
  ["co so ben cat", "Cơ sở Bến Cát"],
  ["cong thong tin sv", "Cổng thông tin sinh viên"],
  ["cong thong tin sinh vien", "Cổng thông tin sinh viên"],
  ["dao tao", "Đào tạo"],
  ["e learning", "E-Learning"],
  ["gioi thieu", "Giới thiệu"],
  ["ho tro nguoi hoc", "Hỗ trợ người học"],
  ["hoc lieu so", "Học liệu số"],
  ["lien he", "Liên hệ"],
  ["quy trinh", "Quy trình"],
  ["thu vien hoc lieu", "Thư viện học liệu"],
  ["tien ich", "Tiện ích"],
  ["tuyen sinh", "Tuyển sinh"],
  ["van bang chung chi", "Văn bằng chứng chỉ"],
  ["faq chung", "FAQ Chung"],
]);

const toLookupKey = (value) => normalizeSearchValue(value);

const restoreVietnameseLabel = (value, fallback = "") => {
  const clean = normalize(value || fallback);
  if (!clean) return "";
  return VIETNAMESE_LABEL_MAP.get(toLookupKey(clean)) || clean;
};

const capitalizeFirst = (value) => {
  const clean = normalize(value);
  if (!clean) return "";
  return clean.charAt(0).toLocaleUpperCase("vi-VN") + clean.slice(1);
};

const sentenceCase = (value, fallback = "") => {
  const clean = restoreVietnameseLabel(value, fallback);
  return clean ? capitalizeFirst(clean) : "";
};

const formatDate = (value) => {
  if (!value) return "";
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return "";
  return new Intl.DateTimeFormat("vi-VN").format(date);
};

const truncateText = (value, limit = PREVIEW_LIMIT) => {
  const clean = normalize(value);
  if (clean.length <= limit) return { text: clean, truncated: false };
  return { text: `${clean.slice(0, limit).trim()}...`, truncated: true };
};

const getPageWindow = (pageCount, pageIndex) => {
  if (pageCount <= MAX_VISIBLE_PAGES) {
    return Array.from({ length: pageCount }, (_, index) => index);
  }

  const half = Math.floor(MAX_VISIBLE_PAGES / 2);
  let start = Math.max(0, pageIndex - half);
  let end = start + MAX_VISIBLE_PAGES;

  if (end > pageCount) {
    end = pageCount;
    start = end - MAX_VISIBLE_PAGES;
  }

  return Array.from({ length: end - start }, (_, index) => start + index);
};

const findBestTabForKeyword = (datasets, keyword) => {
  const normalizedKeyword = normalizeSearchValue(keyword);
  if (!normalizedKeyword) return null;

  const tabOrder = ["faq", "procedure", "admission", "tuition"];
  const matches = tabOrder
    .map((tab) => {
      const rows = datasets[tab] || [];
      const matchCount = rows.reduce((count, item) => {
        const haystack = normalizeSearchValue(item.search);
        return haystack.includes(normalizedKeyword) ? count + 1 : count;
      }, 0);

      return { tab, matchCount };
    })
    .filter((item) => item.matchCount > 0)
    .sort((left, right) => right.matchCount - left.matchCount);

  return matches[0]?.tab || null;
};

const pickPreferredText = (currentValue, nextValue) => {
  const current = normalize(currentValue);
  const next = normalize(nextValue);
  if (!current) return nextValue;
  if (!next) return currentValue;
  return next.length < current.length ? nextValue : currentValue;
};

const dedupeFaqItems = (items) => {
  const uniqueMap = new Map();

  (Array.isArray(items) ? items : []).forEach((item) => {
    const answerKey = normalizeSearchValue(item?.answer || item?.content || "");
    const questionKey = normalizeSearchValue(item?.question || "");
    const categoryKey = String(item?.categoryId || "");
    const moduleKey = normalizeSearchValue(item?.moduleCode || "");
    const dedupeKey = answerKey
      ? `${categoryKey}|${moduleKey}|${answerKey}`
      : `${categoryKey}|${moduleKey}|${questionKey}|${String(item?.id || "")}`;

    const existing = uniqueMap.get(dedupeKey);
    if (!existing) {
      uniqueMap.set(dedupeKey, item);
      return;
    }

    uniqueMap.set(dedupeKey, {
      ...existing,
      question: pickPreferredText(existing.question, item.question),
      answer: pickPreferredText(existing.answer, item.answer),
      sortOrder: Math.min(Number(existing.sortOrder || Number.MAX_SAFE_INTEGER), Number(item.sortOrder || Number.MAX_SAFE_INTEGER)),
    });
  });

  return Array.from(uniqueMap.values()).sort(
    (left, right) => Number(left?.sortOrder || 0) - Number(right?.sortOrder || 0),
  );
};

const FaqContentSectionConnected = () => {
  const [activeTab, setActiveTab] = useState("faq");
  const [openRowId, setOpenRowId] = useState(null);
  const [expandedBody, setExpandedBody] = useState({});
  const [searchValue, setSearchValue] = useState("");
  const [activeFilter, setActiveFilter] = useState("all");
  const [pageIndex, setPageIndex] = useState(0);
  const [faqs, setFaqs] = useState([]);
  const [faqCategories, setFaqCategories] = useState([]);
  const [procedures, setProcedures] = useState([]);
  const [procedureCategories, setProcedureCategories] = useState([]);
  const [tuitionPolicies, setTuitionPolicies] = useState([]);
  const [admissionSteps, setAdmissionSteps] = useState([]);
  const [status, setStatus] = useState("");

  useEffect(() => {
    Promise.all([
      contentApi.faqs(),
      contentApi.faqCategories(),
      contentApi.procedures(),
      contentApi.procedureCategories(),
      contentApi.tuitionPolicies(),
      contentApi.admissionSteps(),
    ])
      .then(([faqResult, faqCategoryResult, procedureResult, procedureCategoryResult, tuitionResult, admissionResult]) => {
        const safeFaqs = Array.isArray(faqResult) ? faqResult : [];
        const safeFaqCategories = Array.isArray(faqCategoryResult) ? faqCategoryResult : [];
        const safeProcedures = Array.isArray(procedureResult) ? procedureResult : [];
        const safeProcedureCategories = Array.isArray(procedureCategoryResult) ? procedureCategoryResult : [];
        const safeTuition = Array.isArray(tuitionResult) ? tuitionResult : [];
        const safeAdmission = Array.isArray(admissionResult) ? admissionResult : [];

        setFaqs(safeFaqs);
        setFaqCategories(safeFaqCategories);
        setProcedures(safeProcedures);
        setProcedureCategories(safeProcedureCategories);
        setTuitionPolicies(safeTuition);
        setAdmissionSteps(safeAdmission);
        notifyInfo(
          `FAQ: ${safeFaqs.length}, Thủ tục: ${safeProcedures.length}, Học phí: ${safeTuition.length}.`,
          "Nội dung đã được tải",
        );
      })
      .catch((error) => {
        const message = error.message || "Không tải được nội dung.";
        setStatus(message);
        notifyError(message, "Tải nội dung thất bại");
      });
  }, []);

  const datasets = useMemo(() => ({
    faq: dedupeFaqItems(faqs).map((item) => ({
      id: `faq-${item.id}`,
      title: sentenceCase(item.question, "Câu hỏi thường gặp"),
      body: sentenceCase(item.answer),
      search: [
        item.question,
        item.answer,
        item.moduleCode,
        faqCategories.find((category) => String(category.id) === String(item.categoryId))?.name,
      ].filter(Boolean).join(" "),
      filterValue: item.categoryId ? String(item.categoryId) : item.moduleCode || "all",
      badge: sentenceCase(item.moduleCode, "FAQ"),
      meta: sentenceCase(item.visibility === "PUBLIC" ? "Công khai" : item.visibility, "Thông tin chung"),
    })),
    procedure: procedures.map((item) => ({
      id: `procedure-${item.id}`,
      title: sentenceCase(item.name, "Thủ tục sinh viên"),
      body: sentenceCase(item.detailSteps || item.requiredDocuments || item.shortDescription),
      summary: sentenceCase(item.shortDescription || item.requiredDocuments || item.location, "Chưa có mô tả ngắn."),
      search: [
        item.name,
        item.shortDescription,
        item.detailSteps,
        item.requiredDocuments,
        item.location,
        item.code,
        procedureCategories.find((category) => String(category.id) === String(item.categoryId))?.name,
      ].filter(Boolean).join(" "),
      filterValue: item.categoryId ? String(item.categoryId) : "all",
      badge: sentenceCase(item.code, "Thá»§ tá»¥c"),
      location: sentenceCase(item.location, "Äang cáº­p nháº­t"),
      link: item.onlineUrl || "",
    })),
    admission: admissionSteps.map((item) => ({
      id: `admission-${item.id}`,
      title: sentenceCase(item.name, "BÆ°á»›c nháº­p há»c"),
      body: sentenceCase(item.description || item.requiredDocuments),
      summary: sentenceCase(item.requiredDocuments || item.location, "BÆ°á»›c nháº­p há»c cáº§n thá»±c hiá»‡n."),
      search: [item.name, item.description, item.requiredDocuments, item.location].filter(Boolean).join(" "),
      filterValue: item.required ? "required" : "optional",
      badge: item.required ? "Báº¯t buá»™c" : "TĂ¹y chá»n",
      meta: sentenceCase(item.location || `BÆ°á»›c ${item.sortOrder || "-"}`),
    })),
    tuition: tuitionPolicies.map((item) => ({
      id: `tuition-${item.id}`,
      title: sentenceCase(item.title, "ThĂ´ng tin há»c phĂ­"),
      body: sentenceCase(item.feeContent || item.note),
      summary: [sentenceCase(item.programName), item.year, formatDate(item.paymentDeadline)].filter(Boolean).join(" â€¢ ") || "ThĂ´ng tin há»c phĂ­",
      search: [item.title, item.programName, item.year, item.feeContent, item.note].filter(Boolean).join(" "),
      filterValue: item.year || "all",
      badge: sentenceCase(item.year, "Há»c phĂ­"),
      meta: sentenceCase(item.programName, "Ăp dá»¥ng chung"),
      deadline: formatDate(item.paymentDeadline),
    })),
  }), [admissionSteps, faqCategories, faqs, procedureCategories, procedures, tuitionPolicies]);

  useEffect(() => {
    const handleSearchChange = (event) => {
      const nextValue = typeof event?.detail?.value === "string" ? event.detail.value : "";
      const shouldAutoSelectTab = Boolean(event?.detail?.submit);
      setSearchValue(nextValue);
      setPageIndex(0);

      if (shouldAutoSelectTab) {
        const nextTab = findBestTabForKeyword(datasets, nextValue);
        if (nextTab) {
          setActiveTab(nextTab);
        }
      }
    };

    window.addEventListener(FAQ_SEARCH_EVENT, handleSearchChange);
    return () => window.removeEventListener(FAQ_SEARCH_EVENT, handleSearchChange);
  }, [datasets]);

  useEffect(() => {
    setOpenRowId(null);
    setExpandedBody({});
    setActiveFilter("all");
    setPageIndex(0);
  }, [activeTab]);

  const updateSearchValue = (value, options = {}) => {
    const nextValue = String(value || "");
    const shouldAutoSelectTab = Boolean(options.submit);
    setSearchValue(nextValue);
    setPageIndex(0);

    if (shouldAutoSelectTab) {
      const nextTab = findBestTabForKeyword(datasets, nextValue);
      if (nextTab) {
        setActiveTab(nextTab);
      }
    }

    window.dispatchEvent(new CustomEvent(FAQ_SEARCH_EVENT, { detail: { value: nextValue, ...options } }));
  };

  const scrollToContentTop = () => {
    document.getElementById(CONTENT_SECTION_ID)?.scrollIntoView({ behavior: "smooth", block: "start" });
  };

  const UNUSED_DATASETS_LEGACY = useMemo(() => ({
    faq: faqs.map((item) => ({
      id: `faq-${item.id}`,
      title: sentenceCase(item.question, "Câu hỏi thường gặp"),
      body: sentenceCase(item.answer),
      search: [
        item.question,
        item.answer,
        item.moduleCode,
        faqCategories.find((category) => String(category.id) === String(item.categoryId))?.name,
      ].filter(Boolean).join(" "),
      filterValue: item.categoryId ? String(item.categoryId) : item.moduleCode || "all",
      badge: sentenceCase(item.moduleCode, "FAQ"),
      meta: sentenceCase(item.visibility === "PUBLIC" ? "Công khai" : item.visibility, "Thông tin chung"),
    })),
    procedure: procedures.map((item) => ({
      id: `procedure-${item.id}`,
      title: sentenceCase(item.name, "Thủ tục sinh viên"),
      body: sentenceCase(item.detailSteps || item.requiredDocuments || item.shortDescription),
      summary: sentenceCase(item.shortDescription || item.requiredDocuments || item.location, "Chưa có mô tả ngắn."),
      search: [
        item.name,
        item.shortDescription,
        item.detailSteps,
        item.requiredDocuments,
        item.location,
        item.code,
        procedureCategories.find((category) => String(category.id) === String(item.categoryId))?.name,
      ].filter(Boolean).join(" "),
      filterValue: item.categoryId ? String(item.categoryId) : "all",
      badge: sentenceCase(item.code, "Thủ tục"),
      location: sentenceCase(item.location, "Đang cập nhật"),
      link: item.onlineUrl || "",
    })),
    admission: admissionSteps.map((item) => ({
      id: `admission-${item.id}`,
      title: sentenceCase(item.name, "Bước nhập học"),
      body: sentenceCase(item.description || item.requiredDocuments),
      summary: sentenceCase(item.requiredDocuments || item.location, "Bước nhập học cần thực hiện."),
      search: [item.name, item.description, item.requiredDocuments, item.location].filter(Boolean).join(" "),
      filterValue: item.required ? "required" : "optional",
      badge: item.required ? "Bắt buộc" : "Tùy chọn",
      meta: sentenceCase(item.location || `Bước ${item.sortOrder || "-"}`),
    })),
    tuition: tuitionPolicies.map((item) => ({
      id: `tuition-${item.id}`,
      title: sentenceCase(item.title, "Thông tin học phí"),
      body: sentenceCase(item.feeContent || item.note),
      summary: [sentenceCase(item.programName), item.year, formatDate(item.paymentDeadline)].filter(Boolean).join(" • ") || "Thông tin học phí",
      search: [item.title, item.programName, item.year, item.feeContent, item.note].filter(Boolean).join(" "),
      filterValue: item.year || "all",
      badge: sentenceCase(item.year, "Học phí"),
      meta: sentenceCase(item.programName, "Áp dụng chung"),
      deadline: formatDate(item.paymentDeadline),
    })),
  }), [admissionSteps, faqCategories, faqs, procedureCategories, procedures, tuitionPolicies]);

  const filterOptions = useMemo(() => {
    if (activeTab === "faq") {
      return [
        { value: "all", label: "Tất cả" },
        ...faqCategories.map((item) => ({ value: String(item.id), label: sentenceCase(item.name, "Khác") })),
      ];
    }
    if (activeTab === "procedure") {
      return [
        { value: "all", label: "Tất cả" },
        ...procedureCategories.map((item) => ({ value: String(item.id), label: sentenceCase(item.name, "Khác") })),
      ];
    }
    if (activeTab === "admission") {
      return [
        { value: "all", label: "Tất cả" },
        { value: "required", label: "Bắt buộc" },
        { value: "optional", label: "Tùy chọn" },
      ];
    }

    const years = Array.from(new Set(tuitionPolicies.map((item) => item.year).filter(Boolean)));
    return [
      { value: "all", label: "Tất cả" },
      ...years.map((year) => ({ value: year, label: sentenceCase(year) })),
    ];
  }, [activeTab, faqCategories, procedureCategories, tuitionPolicies]);

  const quickSuggestions = useMemo(() => {
    const baseSuggestions = {
      faq: ["Nhập học", "Học phí", "Hồ sơ sinh viên", "Cổng thông tin sinh viên"],
      procedure: ["Xác nhận sinh viên", "Bảng điểm", "Bảo lưu kết quả", "Miễn giảm học phí"],
      admission: ["Hồ sơ nhập học", "Kê khai trực tuyến", "Lịch nhập học", "Giấy báo nhập học"],
      tuition: ["Hạn thanh toán", "Biểu phí", "Chính sách miễn giảm", "Thanh toán trực tuyến"],
    };

    const source = datasets[activeTab] || [];
    const dynamicItems = source
      .flatMap((item) => [item.title, item.badge, item.meta])
      .map((item) => sentenceCase(item))
      .filter(Boolean);

    return Array.from(new Set([...baseSuggestions[activeTab], ...dynamicItems])).slice(0, 6);
  }, [activeTab, datasets]);

  const datasetStats = useMemo(() => ({
    faq: datasets.faq.length,
    procedure: datasets.procedure.length,
    admission: datasets.admission.length,
    tuition: datasets.tuition.length,
  }), [datasets]);

  const filteredRows = useMemo(() => {
    const keyword = normalizeSearchValue(searchValue);
    return (datasets[activeTab] || []).filter((item) => {
      const matchesFilter = activeFilter === "all" || item.filterValue === activeFilter;
      const haystack = normalizeSearchValue(item.search);
      const matchesSearch = !keyword || haystack.includes(keyword);
      return matchesFilter && matchesSearch;
    });
  }, [activeFilter, activeTab, datasets, searchValue]);

  useEffect(() => {
    const keyword = normalizeSearchValue(searchValue);
    if (!keyword) return;

    const activeHasMatches = (datasets[activeTab] || []).some((item) =>
      normalizeSearchValue(item.search).includes(keyword),
    );

    if (activeHasMatches) return;

    const nextTab = findBestTabForKeyword(datasets, searchValue);
    if (nextTab && nextTab !== activeTab) {
      setActiveTab(nextTab);
    }
  }, [activeTab, datasets, searchValue]);

  const totalPages = Math.max(1, Math.ceil(filteredRows.length / PAGE_SIZE));
  const pageTabs = useMemo(
    () => Array.from({ length: totalPages }, (_, index) => {
      const start = index * PAGE_SIZE + 1;
      const end = Math.min((index + 1) * PAGE_SIZE, filteredRows.length);
      return { index, label: `${start}-${end}` };
    }),
    [filteredRows.length, totalPages],
  );

  const visiblePages = useMemo(() => getPageWindow(totalPages, pageIndex), [pageIndex, totalPages]);
  const currentRows = useMemo(
    () => filteredRows.slice(pageIndex * PAGE_SIZE, pageIndex * PAGE_SIZE + PAGE_SIZE),
    [filteredRows, pageIndex],
  );

  useEffect(() => {
    if (pageIndex >= totalPages) setPageIndex(0);
  }, [pageIndex, totalPages]);

  const quickProcedures = useMemo(() => procedures.slice(0, 4), [procedures]);
  const activeMeta = TAB_META[activeTab];
  const ActiveIcon = activeMeta.icon;
  const pageSummary = pageTabs[pageIndex] || { label: "1-0" };

  return (
    <section className="faq-content" id={CONTENT_SECTION_ID}>
      <div className="faq-content__container">
        <div className="faq-content__header">
          <div>
            <div className="faq-content__eyebrow">Tra cứu nhanh</div>
            <h2 className="faq-content__title">FAQ, thủ tục và thông tin học vụ theo cách dễ đọc hơn</h2>
            <p className="faq-content__subtitle">
              Tìm nhanh theo từ khóa, lọc theo nhóm nội dung, mở rộng khi cần và chuyển trang gọn hơn khi danh sách dài.
            </p>
          </div>

          <label className="faq-content__search">
            <Search size={18} />
            <input
              className="faq-content__search-input"
              value={searchValue}
              onChange={(event) => updateSearchValue(event.target.value)}
              placeholder="Tìm câu hỏi, thủ tục, học phí..."
            />
            {normalize(searchValue) && (
              <button
                type="button"
                className="faq-content__search-clear"
                onClick={() => updateSearchValue("")}
                aria-label="Xóa từ khóa tìm kiếm"
              >
                <X size={16} />
              </button>
            )}
          </label>
        </div>

        <div className="faq-content__quick-search">
          <span className="faq-content__quick-label">Gợi ý nhanh:</span>
          <div className="faq-content__quick-chips">
            {quickSuggestions.map((item) => (
              <button
                key={item}
                type="button"
                className={`faq-content__quick-chip ${normalizeSearchValue(searchValue) === normalizeSearchValue(item) ? "faq-content__quick-chip--active" : ""}`}
                onClick={() => {
                  updateSearchValue(item, { submit: true });
                  scrollToContentTop();
                }}
              >
                {item}
              </button>
            ))}
          </div>
        </div>

        <div className="faq-content__toolbar">
          <div className="faq-content__filters">
            {filterOptions.map((item) => (
              <button
                key={item.value}
                className={`faq-content__filter ${activeFilter === item.value ? "faq-content__filter--active" : ""}`}
                onClick={() => {
                  setActiveFilter(item.value);
                  setPageIndex(0);
                }}
              >
                {item.label}
              </button>
            ))}
          </div>

          {pageTabs.length > 1 && (
            <div className="faq-content__pagination">
              <div className="faq-content__page-summary">
                <strong>Trang {pageIndex + 1}</strong>
                <span>{pageSummary.label}</span>
              </div>

              <div className="faq-content__page-tabs">
                <button
                  type="button"
                  className="faq-content__page-nav"
                  onClick={() => setPageIndex((current) => Math.max(0, current - 1))}
                  disabled={pageIndex === 0}
                  aria-label="Trang trước"
                >
                  <ChevronLeft size={16} />
                </button>

                {visiblePages[0] > 0 && <span className="faq-content__page-ellipsis">...</span>}

                {visiblePages.map((item) => (
                  <button
                    key={item}
                    className={`faq-content__page-tab ${pageIndex === item ? "faq-content__page-tab--active" : ""}`}
                    onClick={() => setPageIndex(item)}
                  >
                    {pageTabs[item]?.label}
                  </button>
                ))}

                {visiblePages[visiblePages.length - 1] < totalPages - 1 && (
                  <span className="faq-content__page-ellipsis">...</span>
                )}

                <button
                  type="button"
                  className="faq-content__page-nav"
                  onClick={() => setPageIndex((current) => Math.min(totalPages - 1, current + 1))}
                  disabled={pageIndex === totalPages - 1}
                  aria-label="Trang sau"
                >
                  <ChevronRight size={16} />
                </button>
              </div>
            </div>
          )}
        </div>

        {status && <div className="faq-content__status">{status}</div>}

        <div className="faq-content__layout">
          <div className="faq-content__left">
            <div className="faq-content__heading">
              <span className="faq-content__heading-icon"><ActiveIcon size={22} /></span>
              <span>{activeMeta.label}</span>
              <small>{filteredRows.length} mục</small>
            </div>

            {activeTab === "procedure" ? (
              <div className="faq-table-card">
                <div className="faq-table">
                  <div className="faq-table__row faq-table__head">
                    <div className="faq-table__cell faq-table__cell--name">Nội dung</div>
                    <div className="faq-table__cell faq-table__cell--place">Địa điểm</div>
                    <div className="faq-table__cell faq-table__cell--action">Trực tuyến</div>
                  </div>

                  {currentRows.length ? currentRows.map((item) => {
                    const detailPreview = truncateText(item.body || item.summary);
                    const detailText = sentenceCase(item.body || item.summary);

                    return (
                      <div key={item.id} className="faq-table__group">
                        <button
                          className={`faq-table__row faq-table__row--body ${openRowId === item.id ? "faq-table__row--active" : ""}`}
                          onClick={() => setOpenRowId(openRowId === item.id ? null : item.id)}
                        >
                          <div className="faq-table__cell faq-table__cell--name">
                            <div className="faq-table__title">{item.title}</div>
                            <div className="faq-table__summary">{item.summary}</div>
                          </div>
                          <div className="faq-table__cell faq-table__cell--place">{item.location}</div>
                          <div className="faq-table__cell faq-table__cell--action">
                            {item.link ? (
                              <a href={item.link} target="_blank" rel="noreferrer" onClick={(event) => event.stopPropagation()}>
                                Mở link <ExternalLink size={14} />
                              </a>
                            ) : (
                              <span>Không có</span>
                            )}
                          </div>
                        </button>

                        {openRowId === item.id && (
                          <div className="faq-table__detail">
                            <div className="faq-table__detail-badge">{item.badge}</div>
                            <p>{expandedBody[item.id] ? detailText : detailPreview.text}</p>
                            {detailPreview.truncated && (
                              <button
                                className="faq-content__more"
                                onClick={() => setExpandedBody((current) => ({ ...current, [item.id]: !current[item.id] }))}
                              >
                                {expandedBody[item.id] ? "Thu gọn" : "Xem thêm"}
                              </button>
                            )}
                          </div>
                        )}
                      </div>
                    );
                  }) : (
                    <div className="faq-content__empty">{activeMeta.empty}</div>
                  )}
                </div>
              </div>
            ) : (
              <div className="faq-accordion">
                {currentRows.length ? currentRows.map((item) => {
                  const isOpen = openRowId === item.id;
                  const preview = truncateText(item.body || item.summary || "");
                  const fullText = sentenceCase(item.body || item.summary || "");

                  return (
                    <div key={item.id} className={`faq-accordion__item ${isOpen ? "faq-accordion__item--open" : ""}`}>
                      <button className="faq-accordion__question" onClick={() => setOpenRowId(isOpen ? null : item.id)}>
                        <div className="faq-accordion__question-main">
                          <span className="faq-accordion__badge">{item.badge}</span>
                          <h3 className="faq-accordion__question-text">{item.title}</h3>
                          <div className="faq-accordion__meta">{item.meta || item.summary}</div>
                        </div>
                        <span className="faq-accordion__chevron"><ChevronDown size={18} /></span>
                      </button>

                      {isOpen && (
                        <div className="faq-accordion__answer">
                          <p>{expandedBody[item.id] ? fullText : preview.text}</p>
                          {preview.truncated && (
                            <button
                              className="faq-content__more"
                              onClick={() => setExpandedBody((current) => ({ ...current, [item.id]: !current[item.id] }))}
                            >
                              {expandedBody[item.id] ? "Thu gọn" : "Xem thêm"}
                            </button>
                          )}
                          {item.deadline && <div className="faq-accordion__note">Hạn thanh toán: {item.deadline}</div>}
                        </div>
                      )}
                    </div>
                  );
                }) : (
                  <div className="faq-content__empty">{activeMeta.empty}</div>
                )}
              </div>
            )}
          </div>

          <aside className="faq-content__right">
            <div className="faq-side-card">
              <div className="faq-side-card__label">Tổng quan</div>
              <div className="faq-side-card__stats">
                <div>
                  <strong>{datasetStats.faq}</strong>
                  <span>FAQ</span>
                </div>
                <div>
                  <strong>{datasetStats.procedure}</strong>
                  <span>Thủ tục</span>
                </div>
                <div>
                  <strong>{datasetStats.admission}</strong>
                  <span>Nhập học</span>
                </div>
                <div>
                  <strong>{datasetStats.tuition}</strong>
                  <span>Học phí</span>
                </div>
              </div>
            </div>

            <div className="faq-side-card">
              <div className="faq-side-card__label">Thủ tục nên xem</div>
              <div className="quick-procedure">
                {quickProcedures.map((procedure) => (
                  <button
                    className="quick-procedure__card"
                    key={procedure.id}
                    onClick={() => {
                      setActiveTab("procedure");
                      updateSearchValue(sentenceCase(procedure.name));
                      scrollToContentTop();
                    }}
                  >
                    <div className="quick-procedure__content">
                      <h4 className="quick-procedure__title">{sentenceCase(procedure.name)}</h4>
                      <p className="quick-procedure__text">{sentenceCase(procedure.shortDescription || procedure.location, "Xem chi tiết thủ tục.")}</p>
                    </div>
                  </button>
                ))}
              </div>
            </div>
          </aside>
        </div>
      </div>
    </section>
  );
};

export default FaqContentSectionConnected;
