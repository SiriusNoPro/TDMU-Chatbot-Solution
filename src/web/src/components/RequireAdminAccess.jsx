import React, { useEffect, useState } from "react";
import { Navigate, useLocation } from "react-router-dom";
import { identityApi } from "../services/api";
import { clearStoredAuth, hasAdminAccess, isTdmuEmail } from "../utils/auth";

const RequireAdminAccess = ({ children }) => {
  const location = useLocation();
  const redirect = encodeURIComponent(`${location.pathname}${location.search}`);
  const [sessionState, setSessionState] = useState(() => (hasAdminAccess() ? "checking" : "denied"));

  useEffect(() => {
    let active = true;

    if (!hasAdminAccess()) {
      return () => {
        active = false;
      };
    }

    const verifySession = async () => {
      try {
        const result = await identityApi.validate();
        const user = result?.user;
        const roleCode = String(user?.roleCode || "").trim().toUpperCase();
        const hasServerAdminAccess = isTdmuEmail(user?.email) && ["ADMIN", "STAFF"].includes(roleCode);

        if (!active) return;

        if (result?.valid === false || !hasServerAdminAccess) {
          clearStoredAuth();
          setSessionState("denied");
          return;
        }

        setSessionState("allowed");
      } catch {
        if (!active) return;
        clearStoredAuth();
        setSessionState("denied");
      }
    };

    verifySession();
    return () => {
      active = false;
    };
  }, []);

  if (sessionState === "checking") {
    return <div className="admin-empty">Đang xác thực phiên quản trị...</div>;
  }

  if (sessionState !== "allowed") {
    return <Navigate to={`/admin/?redirect=${redirect}`} replace />;
  }

  return children;
};

export default RequireAdminAccess;
