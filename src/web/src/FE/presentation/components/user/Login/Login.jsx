import React, { useEffect, useRef, useState } from "react";
import "./Login.css";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import { APP_ROUTES } from "../../../../../utils/appRoutes";
import { identityApi } from "../../../../../services/api";
import { notifyError, notifyInfo, notifySuccess, notifyWarning } from "../../../../../utils/feedback";
import { isTdmuEmail } from "../../../../../utils/auth";

const Icons = {
  graduationCap: (
    <svg viewBox="0 0 24 24" fill="currentColor" stroke="none">
      <path d="M12 3L1 9l4 2.18v6L12 21l7-3.82v-6l2-1.09V17h2V9L12 3zm6.82 6L12 12.72 5.18 9 12 5.28 18.82 9zM17 15.99l-5 2.73-5-2.73v-3.72l5 2.73 5-2.73v3.72z" />
    </svg>
  ),
  brain: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d="M9.5 2h5" />
      <path d="M12 2v20" />
      <path d="M12 22c-2.5 0-5-2-5-5 0-1.5 1-2.5 2-3.5C8 12.5 8 11 8 9.5c0-2 1.5-3.5 4-3.5s4 1.5 4 3.5c0 1.5 0 3 1 4 1 1 2 2 2 3.5 0 3-2.5 5-5 5z" />
      <path d="M9.5 6a2.5 2.5 0 0 0 0 5" />
      <path d="M14.5 6a2.5 2.5 0 0 1 0 5" />
      <path d="M7 16a2 2 0 0 1 0-4" />
      <path d="M17 16a2 2 0 0 0 0-4" />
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

const getRedirectPath = (authResult) => {
  const roleCode = authResult?.user?.roleCode?.toUpperCase();
  return roleCode === "ADMIN" || roleCode === "STAFF" ? "/admin-dashboard" : "/";
};

const LoginTDMU = () => {
  const [showPassword, setShowPassword] = useState(false);
  const [googleSubmitting, setGoogleSubmitting] = useState(false);
  const [usernameOrEmail, setUsernameOrEmail] = useState("");
  const [password, setPassword] = useState("");
  const [status, setStatus] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const googleButtonRef = useRef(null);
  const googleShellRef = useRef(null);
  const googleClientId = import.meta.env.VITE_GOOGLE_CLIENT_ID || "";
  const redirectTarget = searchParams.get("redirect") || "";

  const persistAndRedirect = (result, message) => {
    localStorage.setItem("tdmu_auth", JSON.stringify(result));
    setStatus(message);
    notifySuccess(message, "Đăng nhập thành công");
    const nextPath = redirectTarget && isTdmuEmail(result?.user?.email) ? redirectTarget : getRedirectPath(result);
    setTimeout(() => navigate(nextPath), 450);
  };

  const handleSubmit = async (event) => {
    event.preventDefault();
    if (!usernameOrEmail.trim() || !password.trim()) {
      const message = "Vui lòng nhập đầy đủ tài khoản và mật khẩu.";
      setStatus(message);
      notifyWarning(message, "Thiếu thông tin");
      return;
    }

    setSubmitting(true);
    setStatus("");

    try {
      const result = await identityApi.login({ usernameOrEmail, password });
      persistAndRedirect(result, "Đăng nhập thành công. Hệ thống đang chuyển hướng...");
    } catch (error) {
      const message = error.message || "Đăng nhập không thành công.";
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
      notifyInfo("Đang xác thực tài khoản Google Workspace...", "Google Sign-In");
      const result = await identityApi.googleLogin({ credential });
      persistAndRedirect(result, "Đăng nhập Google Workspace thành công.");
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
    const scriptId = "tdmu-google-gsi";

    const renderGoogleButton = () => {
      if (cancelled || !window.google?.accounts?.id || !googleButtonRef.current) return;

      googleButtonRef.current.innerHTML = "";
      const buttonWidth = Math.max(
        260,
        Math.floor(
          googleShellRef.current?.getBoundingClientRect().width
          || googleButtonRef.current.parentElement?.getBoundingClientRect().width
          || googleButtonRef.current.clientWidth
          || 320,
        ),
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

    const existingScript = document.getElementById(scriptId);
    const handleResize = () => renderGoogleButton();
    window.addEventListener("resize", handleResize);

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
          <div className="login-logo__icon">{Icons.graduationCap}</div>
          <span className="login-logo__text">Thủ Dầu Một University</span>
        </div>

        <div className="login-hero">
          <div className="login-hero__outer">
            <div className="login-hero__inner">
              <div className="login-hero__icon">{Icons.brain}</div>
              <h2 className="login-hero__title">Cổng truy cập TDMU AI</h2>
              <p className="login-hero__desc">
                Đăng nhập để tra cứu thông tin học vụ, tìm phòng học, sử dụng bản đồ khuôn viên và gửi yêu cầu hỗ trợ trong cùng một trải nghiệm.
              </p>
              <div className="login-hero__chips">
                <span>Học vụ</span>
                <span>Bản đồ số</span>
                <span>Hỗ trợ người dùng</span>
              </div>
            </div>
          </div>
        </div>

        <div className="login-trust-grid">
          <div className="login-trust-card">
            <strong>Tra cứu nhanh</strong>
            <span>Một tài khoản để truy cập FAQ, phòng học và các công cụ hỗ trợ.</span>
          </div>
          <div className="login-trust-card">
            <strong>Bảo mật đăng nhập</strong>
            <span>Đăng nhập Google Workspace được ưu tiên cho các phân hệ bản đồ, support và admin.</span>
          </div>
        </div>

        <div className="login-footer-left">
          <div className="login-footer-left__brand">ĐỒNG HÀNH CÙNG NGƯỜI HỌC</div>
          <div className="login-footer-left__copy">
            © 2024 THỦ DẦU MỘT UNIVERSITY. ALL INTELLECTUAL RIGHTS RESERVED.
          </div>
        </div>
      </div>

      <div className="login-right">
        <div className="login-form-shell">
          <div className="login-form-container">
            <div className="login-header">
              <h1>Đăng nhập</h1>
              <p>Chào mừng bạn quay lại với hệ thống TDMU AI</p>
            </div>

            <form className="login-form" onSubmit={handleSubmit}>
              <div className="form-group">
                <label>Email hoặc tài khoản</label>
                <div className="input-wrapper">
                  <span className="input-icon">{Icons.user}</span>
                  <input
                    type="text"
                    placeholder="Nhập mã số sinh viên hoặc email"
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
                    onClick={() => setShowPassword(!showPassword)}
                  >
                    {showPassword ? Icons.eyeOff : Icons.eye}
                  </button>
                </div>
              </div>

              <div className="form-options">
                <label className="checkbox-container">
                  <input type="checkbox" />
                  <span className="checkmark"></span>
                  Ghi nhớ đăng nhập
                </label>
                <Link className="forgot-link" to={APP_ROUTES.forgotPassword}>Quên mật khẩu?</Link>
              </div>

              <button type="submit" className="btn-primary" disabled={submitting}>
                {submitting ? "Đang đăng nhập..." : "Đăng nhập"}
              </button>

              {status && <div className="register-prompt register-prompt--status">{status}</div>}

              <div className="login-divider"><span>HOẶC</span></div>

              <button type="button" className="btn-secondary" disabled>
                <span className="btn-icon">{Icons.globe}</span>
                {googleSubmitting ? "Đang xử lý Google Sign-In..." : "Đăng nhập Google Workspace"}
              </button>

              {googleClientId ? (
                <div className="register-prompt register-prompt--status">
                  <div ref={googleShellRef} className="google-signin-shell">
                    <div ref={googleButtonRef} className="google-signin-button"></div>
                  </div>
                  Chỉ tài khoản `@tdmu.edu.vn` hoặc `@student.tdmu.edu.vn` mới được truy cập bản đồ, support và admin.
                </div>
              ) : (
                <div className="register-prompt register-prompt--status">
                  Chưa cấu hình `VITE_GOOGLE_CLIENT_ID`, nên nút Google Workspace chưa hiển thị.
                </div>
              )}

              <div className="register-prompt">
                Bạn chưa có tài khoản? <Link to={APP_ROUTES.register}>Đăng ký ngay</Link>
              </div>
            </form>
          </div>

          <div className="login-help-strip">
            <Link to={APP_ROUTES.support} className="login-help-card">
              <strong>Cần hỗ trợ tài khoản?</strong>
              <span>Mở cổng hỗ trợ để gửi ticket khi đăng nhập gặp lỗi.</span>
            </Link>
            <Link to={APP_ROUTES.faq} className="login-help-card">
              <strong>Xem nhanh câu hỏi phổ biến</strong>
              <span>Thủ tục, học phí và hướng dẫn cơ bản luôn sẵn sàng trước khi đăng nhập.</span>
            </Link>
          </div>
        </div>

        <div className="login-footer-right">
          <Link to={APP_ROUTES.privacy}>Chính sách bảo mật</Link>
          <Link to={APP_ROUTES.terms}>Điều khoản sử dụng</Link>
          <Link to={APP_ROUTES.support}>Trung tâm hỗ trợ</Link>
        </div>
      </div>
    </div>
  );
};

export default LoginTDMU;
