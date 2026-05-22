import React, { useEffect, useRef, useState } from "react";
import { useNavigate, useSearchParams } from "react-router-dom";
import "../src/FE/presentation/components/user/Login/Login.css";
import { identityApi } from "../src/services/api";
import { hasAdminAccess } from "../src/utils/auth";
import { notifyError, notifyInfo, notifySuccess, notifyWarning } from "../src/utils/feedback";

const Icons = {
  shield: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z" />
      <path d="M9 12l2 2 4-4" />
    </svg>
  ),
  panel: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <rect x="3" y="3" width="7" height="8" rx="1" />
      <rect x="14" y="3" width="7" height="5" rx="1" />
      <rect x="14" y="12" width="7" height="9" rx="1" />
      <rect x="3" y="15" width="7" height="6" rx="1" />
    </svg>
  ),
  user: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d="M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2" />
      <circle cx="12" cy="7" r="4" />
    </svg>
  ),
  lock: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <rect x="3" y="11" width="18" height="11" rx="2" ry="2" />
      <path d="M7 11V7a5 5 0 0 1 10 0v4" />
    </svg>
  ),
  eye: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z" />
      <circle cx="12" cy="12" r="3" />
    </svg>
  ),
  eyeOff: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d="M17.94 17.94A10.07 10.07 0 0 1 12 20c-7 0-11-8-11-8a18.45 18.45 0 0 1 5.06-5.94M9.9 4.24A9.12 9.12 0 0 1 12 4c7 0 11 8 11 8a18.5 18.5 0 0 1-2.16 3.19m-6.72-1.07a3 3 0 1 1-4.24-4.24" />
      <line x1="1" y1="1" x2="23" y2="23" />
    </svg>
  ),
  globe: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <circle cx="12" cy="12" r="10" />
      <line x1="2" y1="12" x2="22" y2="12" />
      <path d="M12 2a15.3 15.3 0 0 1 4 10 15.3 15.3 0 0 1-4 10 15.3 15.3 0 0 1-4-10 15.3 15.3 0 0 1 4-10z" />
    </svg>
  ),
};

const AdminLogin = () => {
  const [showPassword, setShowPassword] = useState(false);
  const [googleSubmitting, setGoogleSubmitting] = useState(false);
  const [usernameOrEmail, setUsernameOrEmail] = useState("");
  const [password, setPassword] = useState("");
  const [status, setStatus] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const googleButtonRef = useRef(null);
  const googleClientId = import.meta.env.VITE_GOOGLE_CLIENT_ID || "";
  const redirectTarget = searchParams.get("redirect") || "/admin/dashboard";

  const persistAdminAndRedirect = (result, message) => {
    localStorage.setItem("tdmu_auth", JSON.stringify(result));

    if (!hasAdminAccess()) {
      localStorage.removeItem("tdmu_auth");
      throw new Error("Tài khoản này không có quyền truy cập khu quản trị.");
    }

    setStatus(message);
    notifySuccess(message, "Đăng nhập quản trị thành công");
    setTimeout(() => navigate(redirectTarget, { replace: true }), 350);
  };

  const handleSubmit = async (event) => {
    event.preventDefault();
    if (!usernameOrEmail.trim() || !password.trim()) {
      const message = "Vui lòng nhập đầy đủ tài khoản quản trị và mật khẩu.";
      setStatus(message);
      notifyWarning(message, "Thieu thong tin");
      return;
    }

    setSubmitting(true);
    setStatus("");

    try {
      const result = await identityApi.login({ usernameOrEmail, password });
      persistAdminAndRedirect(result, "Đăng nhập quản trị thành công. He thong dang chuyen huong...");
    } catch (error) {
      const message = error.message || "Đăng nhập quản trị không thành công.";
      setStatus(message);
      notifyError(message, "Đăng nhập thất bại");
    } finally {
      setSubmitting(false);
    }
  };

  const handleGoogleCredential = async (credential) => {
    if (!credential) return;

    setGoogleSubmitting(true);
    setStatus("");

    try {
      notifyInfo("Đang xác thực Google Workspace cho khu quản trị...", "Google Sign-In");
      const result = await identityApi.googleLogin({ credential });
      persistAdminAndRedirect(result, "Đăng nhập Google Workspace thành công.");
    } catch (error) {
      const message = error.message || "Không xác thực được Google Sign-In.";
      setStatus(message);
      notifyError(message, "Google Sign-In lỗi");
    } finally {
      setGoogleSubmitting(false);
    }
  };

  useEffect(() => {
    if (!googleClientId || !googleButtonRef.current) return undefined;

    let cancelled = false;
    const scriptId = "tdmu-google-gsi-admin";

    const renderGoogleButton = () => {
      if (cancelled || !window.google?.accounts?.id || !googleButtonRef.current) return;

      googleButtonRef.current.innerHTML = "";
      const buttonWidth = Math.max(
        220,
        Math.floor(googleButtonRef.current.parentElement?.clientWidth || googleButtonRef.current.clientWidth || 320),
      );

      window.google.accounts.id.initialize({
        client_id: googleClientId,
        callback: (response) => handleGoogleCredential(response?.credential),
        auto_select: false,
        cancel_on_tap_outside: true,
        use_fedcm_for_prompt: true,
        hd: "tdmu.edu.vn",
      });
      window.google.accounts.id.renderButton(googleButtonRef.current, {
        theme: "outline",
        size: "large",
        shape: "pill",
        text: "signin_with",
        width: buttonWidth,
        hd: "tdmu.edu.vn",
      });
    };

    const handleResize = () => renderGoogleButton();
    window.addEventListener("resize", handleResize);

    const existingScript = document.getElementById(scriptId);
    if (existingScript) {
      renderGoogleButton();
      return () => {
        cancelled = true;
        window.removeEventListener("resize", handleResize);
      };
    }

    const script = document.createElement("script");
    script.id = scriptId;
    script.src = "https://accounts.google.com/gsi/client";
    script.async = true;
    script.defer = true;
    script.onload = renderGoogleButton;
    document.head.appendChild(script);

    return () => {
      cancelled = true;
      window.removeEventListener("resize", handleResize);
    };
  }, [googleClientId]);

  return (
    <div className="login-wrapper">
      <div className="login-left">
        <div className="login-left__glow"></div>

        <div className="login-logo">
          <div className="login-logo__icon">{Icons.shield}</div>
          <span className="login-logo__text">TDMU AI Admin</span>
        </div>

        <div className="login-hero">
          <div className="login-hero__outer">
            <div className="login-hero__inner">
              <div className="login-hero__icon">{Icons.panel}</div>
              <h2 className="login-hero__title">Cổng quản trị dữ liệu admin</h2>
              <p className="login-hero__desc">
                Đăng nhập vào khu quản trị riêng để xử lý nội dung, dữ liệu bản đồ, lịch học, ticket hỗ trợ và phân quyền hệ thống.
              </p>
              <div className="login-hero__chips">
                <span>Admin dashboard</span>
                <span>Dữ liệu nghiệp vụ</span>
                <span>Kiểm soát truy cập</span>
              </div>
            </div>
          </div>
        </div>

        <div className="login-trust-grid">
          <div className="login-trust-card">
            <strong>Luồng riêng cho admin</strong>
            <span>Khu quản trị chạy độc lập tại cổng 5174, tách khỏi giao diện người dùng thông thường.</span>
          </div>
          <div className="login-trust-card">
            <strong>Chỉ tài khoản hợp lệ</strong>
            <span>Hệ thống chỉ cho phép tài khoản có quyền quản trị truy cập vào dashboard admin.</span>
          </div>
        </div>

        <div className="login-footer-left">
          <div className="login-footer-left__brand">ADMIN CONTROL SURFACE</div>
          <div className="login-footer-left__copy">
            © 2024 THU DAU MOT UNIVERSITY. INTERNAL ADMIN ACCESS ONLY.
          </div>
        </div>
      </div>

      <div className="login-right">
        <div className="login-form-shell">
          <div className="login-form-container">
            <div className="login-header">
              <h1>Đăng nhập admin</h1>
              <p>Sử dụng tài khoản quản trị hoặc Google Workspace để vào khu quản trị</p>
            </div>

            <form className="login-form" onSubmit={handleSubmit}>
              <div className="form-group">
                <label>Tài khoản admin</label>
                <div className="input-wrapper">
                  <span className="input-icon">{Icons.user}</span>
                  <input
                    type="text"
                    placeholder="Nhập username hoặc email quản trị"
                    value={usernameOrEmail}
                    onChange={(event) => setUsernameOrEmail(event.target.value)}
                  />
                </div>
              </div>

              <div className="form-group">
                <label>Mật khẩu</label>
                <div className="input-wrapper">
                  <span className="input-icon">{Icons.lock}</span>
                  <input
                    type={showPassword ? "text" : "password"}
                    placeholder="••••••••"
                    value={password}
                    onChange={(event) => setPassword(event.target.value)}
                  />
                  <button
                    type="button"
                    className="input-btn-icon"
                    onClick={() => setShowPassword((value) => !value)}
                  >
                    {showPassword ? Icons.eyeOff : Icons.eye}
                  </button>
                </div>
              </div>

              <button type="submit" className="btn-primary" disabled={submitting}>
                {submitting ? "Đang đăng nhập admin..." : "Vào khu quản trị"}
              </button>

              {status && <div className="register-prompt register-prompt--status">{status}</div>}

              <div className="login-divider"><span>HOẶC</span></div>

              <button type="button" className="btn-secondary" disabled>
                <span className="btn-icon">{Icons.globe}</span>
                {googleSubmitting ? "Đang xử lý Google Sign-In..." : "Đăng nhập Google Workspace"}
              </button>

              {googleClientId ? (
                <div className="register-prompt register-prompt--status">
                  <div className="google-signin-shell">
                    <div ref={googleButtonRef} className="google-signin-button"></div>
                  </div>
                  Chỉ tài khoản có quyền quản trị mới được truy cập khu admin.
                </div>
              ) : (
                <div className="register-prompt register-prompt--status">
                  Chưa cấu hình `VITE_GOOGLE_CLIENT_ID`, nên nút Google Workspace chưa hiển thị.
                </div>
              )}
            </form>
          </div>
        </div>
      </div>
    </div>
  );
};

export default AdminLogin;
