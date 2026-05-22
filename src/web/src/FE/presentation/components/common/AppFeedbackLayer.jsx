import React, { useEffect, useLayoutEffect, useMemo, useRef, useState } from "react";
import { useLocation } from "react-router-dom";

const TYPE_META = {
  success: { icon: "OK", className: "app-toast--success" },
  error: { icon: "!", className: "app-toast--error" },
  warning: { icon: "!", className: "app-toast--warning" },
  info: { icon: "i", className: "app-toast--info" },
};

const DEFAULT_LOADING_LABEL = "Đang tải dữ liệu...";
const MAX_LOADING_LIFETIME_MS = 3000;
const ROUTE_LOADING_LIFETIME_MS = 720;

const ROUTE_LOADING_LABELS = {
  "/": "Đang mở Trang chủ...",
  "/gioi-thieu": "Đang mở trang Giới thiệu...",
  "/faq-thu-tuc": "Đang mở FAQ và Thủ tục...",
  "/tra-cuu-phong-hoc": "Đang mở trang Tra cứu phòng...",
  "/ban-do-tim-duong": "Đang mở Bản đồ và Tìm đường...",
  "/ho-tro": "Đang mở Trung tâm hỗ trợ...",
};

const getRouteLoadingLabel = (pathname) => ROUTE_LOADING_LABELS[pathname] || "Đang chuyển trang...";

export default function AppFeedbackLayer() {
  const location = useLocation();
  const isFirstRouteRenderRef = useRef(true);
  const routeLoadingKeyRef = useRef(null);
  const routeLoadingTimeoutRef = useRef(null);
  const loadingTimeoutsRef = useRef(new Map());
  const [toasts, setToasts] = useState([]);
  const [loadingMap, setLoadingMap] = useState({});

  useEffect(() => {
    const handleNotify = (event) => {
      const detail = event.detail || {};
      const toast = {
        id: detail.id || `${Date.now()}-${Math.random().toString(36).slice(2, 9)}`,
        type: detail.type || "info",
        title: detail.title || "Thông báo",
        message: detail.message || "",
        duration: detail.duration || 3200,
      };

      setToasts((current) => [...current, toast]);
      window.setTimeout(() => {
        setToasts((current) => current.filter((item) => item.id !== toast.id));
      }, toast.duration);
    };

    const handleLoadingStart = (event) => {
      const detail = event.detail || {};
      if (!detail.key) return;

      const existingTimeout = loadingTimeoutsRef.current.get(detail.key);
      if (existingTimeout) {
        window.clearTimeout(existingTimeout);
      }

      const timeoutId = window.setTimeout(() => {
        loadingTimeoutsRef.current.delete(detail.key);
        setLoadingMap((current) => {
          const next = { ...current };
          delete next[detail.key];
          return next;
        });
      }, MAX_LOADING_LIFETIME_MS);

      loadingTimeoutsRef.current.set(detail.key, timeoutId);
      setLoadingMap((current) => ({
        ...current,
        [detail.key]: detail.label || DEFAULT_LOADING_LABEL,
      }));
    };

    const handleLoadingEnd = (event) => {
      const detail = event.detail || {};
      if (!detail.key) return;

      const timeoutId = loadingTimeoutsRef.current.get(detail.key);
      if (timeoutId) {
        window.clearTimeout(timeoutId);
        loadingTimeoutsRef.current.delete(detail.key);
      }

      setLoadingMap((current) => {
        const next = { ...current };
        delete next[detail.key];
        return next;
      });
    };

    window.addEventListener("tdmu:notify", handleNotify);
    window.addEventListener("tdmu:loading-start", handleLoadingStart);
    window.addEventListener("tdmu:loading-end", handleLoadingEnd);

    return () => {
      window.removeEventListener("tdmu:notify", handleNotify);
      window.removeEventListener("tdmu:loading-start", handleLoadingStart);
      window.removeEventListener("tdmu:loading-end", handleLoadingEnd);
      loadingTimeoutsRef.current.forEach((timeoutId) => window.clearTimeout(timeoutId));
      loadingTimeoutsRef.current.clear();
    };
  }, []);

  useLayoutEffect(() => {
    if (isFirstRouteRenderRef.current) {
      isFirstRouteRenderRef.current = false;
      return;
    }

    if (routeLoadingTimeoutRef.current) {
      window.clearTimeout(routeLoadingTimeoutRef.current);
      routeLoadingTimeoutRef.current = null;
    }

    const previousKey = routeLoadingKeyRef.current;
    if (previousKey) {
      setLoadingMap((current) => {
        const next = { ...current };
        delete next[previousKey];
        return next;
      });
    }

    const nextKey = `route-${location.key || Date.now()}`;
    routeLoadingKeyRef.current = nextKey;
    setLoadingMap((current) => ({
      ...current,
      [nextKey]: getRouteLoadingLabel(location.pathname),
    }));

    routeLoadingTimeoutRef.current = window.setTimeout(() => {
      const activeKey = routeLoadingKeyRef.current;
      routeLoadingTimeoutRef.current = null;
      if (!activeKey) return;

      setLoadingMap((current) => {
        const next = { ...current };
        delete next[activeKey];
        return next;
      });
    }, ROUTE_LOADING_LIFETIME_MS);

    return () => {
      if (routeLoadingTimeoutRef.current) {
        window.clearTimeout(routeLoadingTimeoutRef.current);
        routeLoadingTimeoutRef.current = null;
      }
    };
  }, [location.key, location.pathname]);

  const loadingEntries = useMemo(() => Object.entries(loadingMap), [loadingMap]);
  const latestLoadingLabel = loadingEntries.length
    ? loadingEntries[loadingEntries.length - 1][1]
    : DEFAULT_LOADING_LABEL;

  const isLoginRoute = location.pathname === "/login";
  const shouldShowBlockingLoading = loadingEntries.length > 0 && !isLoginRoute;

  return (
    <>
      {shouldShowBlockingLoading && (
        <div className="app-global-loading" role="status" aria-live="polite">
          <div className="app-global-loading__box">
            <div className="app-global-loading__visual" aria-hidden="true">
              <div className="app-global-loading__orb" />
              <div className="app-global-loading__spinner" />
            </div>
            <div className="app-global-loading__content">
              <span className="app-global-loading__eyebrow">TDMU AI</span>
              <strong>{latestLoadingLabel}</strong>
              <div className="app-global-loading__hint">
                Hệ thống đang đồng bộ giao diện và dữ liệu cho bạn.
              </div>
              <div className="app-global-loading__progress" aria-hidden="true">
                <span className="app-global-loading__progress-bar" />
              </div>
            </div>
          </div>
        </div>
      )}

      <div className="app-toast-stack" aria-live="polite" aria-atomic="true">
        {toasts.map((toast) => {
          const meta = TYPE_META[toast.type] || TYPE_META.info;
          return (
            <div key={toast.id} className={`app-toast ${meta.className}`}>
              <div className="app-toast__icon">{meta.icon}</div>
              <div className="app-toast__body">
                <div className="app-toast__title">{toast.title}</div>
                {toast.message && <div className="app-toast__message">{toast.message}</div>}
              </div>
              <button
                type="button"
                className="app-toast__close"
                onClick={() => setToasts((current) => current.filter((item) => item.id !== toast.id))}
              >
                x
              </button>
            </div>
          );
        })}
      </div>
    </>
  );
}
