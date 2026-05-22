import React from "react";
import { Navigate, useLocation } from "react-router-dom";
import { hasAdminAccess, hasTdmuAccess } from "../utils/auth";

const RequireTdmuAccess = ({ children, requireAdmin = false }) => {
  const location = useLocation();
  const redirect = encodeURIComponent(`${location.pathname}${location.search}`);
  const target = `/login?redirect=${redirect}`;

  if (!hasTdmuAccess()) {
    return <Navigate to={target} replace />;
  }

  if (requireAdmin && !hasAdminAccess()) {
    return <Navigate to="/" replace />;
  }

  return children;
};

export default RequireTdmuAccess;
