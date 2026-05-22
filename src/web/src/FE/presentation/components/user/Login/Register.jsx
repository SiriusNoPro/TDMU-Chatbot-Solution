import React, { useState } from 'react';
import './Register.css';
import { Link, useNavigate } from 'react-router-dom';
import { APP_ROUTES } from '../../../../../utils/appRoutes';
import { identityApi } from '../../../../../services/api';
import { notifyError, notifySuccess, notifyWarning } from '../../../../../utils/feedback';

const Icons = {
  logo: (
    <svg viewBox="0 0 24 24" fill="currentColor" stroke="none">
      <path d="M12 3L1 9l4 2.18v6L12 21l7-3.82v-6l2-1.09V17h2V9L12 3zm6.82 6L12 12.72 5.18 9 12 5.28 18.82 9zM17 15.99l-5 2.73-5-2.73v-3.72l5 2.73 5-2.73v3.72z" />
    </svg>
  ),
  lightning: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2" />
    </svg>
  ),
  headset: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d="M3 18v-6a9 9 0 0 1 18 0v6" />
      <path d="M21 19a2 2 0 0 1-2 2h-1a2 2 0 0 1-2-2v-3a2 2 0 0 1 2-2h3zM3 19a2 2 0 0 0 2 2h1a2 2 0 0 0 2-2v-3a2 2 0 0 0-2-2H3z" />
    </svg>
  ),
  map: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <polygon points="3 6 9 3 15 6 21 3 21 18 15 21 9 18 3 21" />
      <line x1="9" y1="3" x2="9" y2="18" />
      <line x1="15" y1="6" x2="15" y2="21" />
    </svg>
  ),
  user: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d="M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2" />
      <circle cx="12" cy="7" r="4" />
    </svg>
  ),
  mail: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d="M4 4h16c1.1 0 2 .9 2 2v12c0 1.1-.9 2-2 2H4c-1.1 0-2-.9-2-2V6c0-1.1.9-2 2-2z" />
      <polyline points="22,6 12,13 2,6" />
    </svg>
  ),
  lock: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <rect x="3" y="11" width="18" height="11" rx="2" ry="2" />
      <path d="M7 11V7a5 5 0 0 1 10 0v4" />
    </svg>
  ),
  chevronDown: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <polyline points="6 9 12 15 18 9" />
    </svg>
  ),
  usersGroup: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2" />
      <circle cx="9" cy="7" r="4" />
      <path d="M23 21v-2a4 4 0 0 0-3-3.87" />
      <path d="M16 3.13a4 4 0 0 1 0 7.75" />
    </svg>
  ),
};

const RegisterTDMU = () => {
  const [form, setForm] = useState({
    displayName: '',
    email: '',
    password: '',
    confirmPassword: '',
    roleCode: 'STUDENT',
  });
  const [status, setStatus] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const navigate = useNavigate();

  const updateField = (field) => (event) => {
    setForm((current) => ({ ...current, [field]: event.target.value }));
  };

  const handleSubmit = async (event) => {
    event.preventDefault();
    if (!form.displayName.trim() || !form.email.trim() || !form.password.trim() || !form.confirmPassword.trim()) {
      const message = 'Vui lòng điền đầy đủ họ tên, email và mật khẩu.';
      setStatus(message);
      notifyWarning(message, 'Thiếu thông tin đăng ký');
      return;
    }

    setSubmitting(true);
    setStatus('');

    if (form.password !== form.confirmPassword) {
      const message = 'Mật khẩu xác nhận không khớp.';
      setStatus(message);
      notifyWarning(message, 'Mật khẩu chưa khớp');
      setSubmitting(false);
      return;
    }

    try {
      await identityApi.register({
        username: form.email,
        email: form.email,
        password: form.password,
        displayName: form.displayName,
        roleCode: form.roleCode,
        phone: null,
        unitIdFromContent: null,
      });
      setStatus('Đăng ký thành công. Hệ thống đang chuyển sang trang đăng nhập.');
      notifySuccess('Tạo tài khoản thành công. Mời bạn đăng nhập để tiếp tục.', 'Đăng ký thành công');
      navigate(APP_ROUTES.login);
    } catch (error) {
      const message = error.message || 'Đăng ký không thành công.';
      setStatus(message);
      notifyError(message, 'Đăng ký thất bại');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="register-wrapper">
      <div className="register-left">
        <div className="register-left__bg-image"></div>
        <div className="register-left__bg-gradient"></div>

        <div className="register-left__content">
          <div className="register-logo">
            <div className="register-logo__icon">{Icons.logo}</div>
            <span className="register-logo__text">TDMU AI Chatbot</span>
          </div>

          <h1 className="register-hero__title">
            Kiến tạo hành trình số tại TDMU
          </h1>

          <div className="register-features">
            <div className="feature-item">
              <div className="feature-icon">{Icons.lightning}</div>
              <div className="feature-text">
                <h3>Truy cập nhanh thông tin</h3>
                <p>FAQ, thủ tục và dữ liệu học vụ được gom trong một giao diện gọn gàng, dễ tra cứu.</p>
              </div>
            </div>

            <div className="feature-item">
              <div className="feature-icon">{Icons.headset}</div>
              <div className="feature-text">
                <h3>Hỗ trợ khi cần</h3>
                <p>Từ câu hỏi phổ biến đến ticket chuyên sâu, người dùng luôn có lộ trình hỗ trợ rõ ràng.</p>
              </div>
            </div>

            <div className="feature-item">
              <div className="feature-icon">{Icons.map}</div>
              <div className="feature-text">
                <h3>Tra cứu bản đồ &amp; lịch học</h3>
                <p>Định vị phòng học, tra cứu khuôn viên và theo dõi thông tin quan trọng trong ngày.</p>
              </div>
            </div>
          </div>

          <div className="register-summary-card">
            <strong>1 tài khoản cho nhiều nhu cầu</strong>
            <span>Đăng nhập để tiếp cận các công cụ tra cứu, hỗ trợ và điều hướng trong hệ sinh thái TDMU AI.</span>
          </div>

          <div className="register-footer-left">
            POWERED BY ADVANCED AI INTELLIGENCE
          </div>
        </div>
      </div>

      <div className="register-right">
        <div className="register-form-shell">
          <div className="register-form-container">
            <div className="register-header">
              <h1>Tạo tài khoản</h1>
              <p>Trở thành thành viên của cộng đồng TDMU AI</p>
            </div>

            <form className="register-form" onSubmit={handleSubmit}>
              <div className="form-group">
                <label>Họ và tên</label>
                <div className="input-wrapper">
                  <span className="input-icon">{Icons.user}</span>
                  <input type="text" placeholder="Nguyễn Văn A" value={form.displayName} onChange={updateField('displayName')} />
                </div>
              </div>

              <div className="form-group">
                <label>Email</label>
                <div className="input-wrapper">
                  <span className="input-icon">{Icons.mail}</span>
                  <input type="email" placeholder="example@tdmu.edu.vn" value={form.email} onChange={updateField('email')} />
                </div>
              </div>

              <div className="form-row">
                <div className="form-group">
                  <label>Mật khẩu</label>
                  <div className="input-wrapper">
                    <span className="input-icon">{Icons.lock}</span>
                    <input type="password" placeholder="••••••••" value={form.password} onChange={updateField('password')} />
                  </div>
                </div>

                <div className="form-group">
                  <label>Xác nhận mật khẩu</label>
                  <div className="input-wrapper">
                    <span className="input-icon">{Icons.lock}</span>
                    <input type="password" placeholder="••••••••" value={form.confirmPassword} onChange={updateField('confirmPassword')} />
                  </div>
                </div>
              </div>

              <div className="form-group">
                <label>Vai trò người dùng</label>
                <div className="input-wrapper select-wrapper">
                  <span className="input-icon">{Icons.usersGroup}</span>
                  <select value={form.roleCode} onChange={updateField('roleCode')}>
                    <option value="" disabled hidden>Chọn vai trò của bạn</option>
                    <option value="STUDENT">Sinh viên</option>
                    <option value="STAFF">Cán bộ / Giảng viên</option>
                    <option value="GUEST">Khách</option>
                  </select>
                  <span className="select-chevron">{Icons.chevronDown}</span>
                </div>
              </div>

              <div className="form-checkbox">
                <label className="checkbox-container">
                  <input type="checkbox" />
                  <span className="checkmark"></span>
                  <span className="checkbox-text">
                    Tôi đồng ý với <Link to={APP_ROUTES.terms}>điều khoản</Link> và <Link to={APP_ROUTES.privacy}>chính sách bảo mật</Link> của hệ thống
                  </span>
                </label>
              </div>

              <button type="submit" className="btn-primary-register" disabled={submitting}>
                {submitting ? 'Đang tạo tài khoản...' : 'Tạo tài khoản'}
              </button>

              {status && <div className="login-prompt login-prompt--status">{status}</div>}

              <div className="login-prompt">
                Đã có tài khoản? <Link to={APP_ROUTES.login}>Đăng nhập</Link>
              </div>
            </form>
          </div>

          <div className="register-info-strip">
            <div className="register-info-card">
              <strong>Khuyến nghị</strong>
              <span>Sử dụng email trường hoặc email liên hệ chính để nhận thông báo chính xác.</span>
            </div>
            <div className="register-info-card">
              <strong>Cần hỗ trợ?</strong>
              <span><Link to={APP_ROUTES.support}>Gửi yêu cầu hỗ trợ</Link> nếu bạn chưa rõ vai trò hoặc gặp lỗi trong quá trình tạo tài khoản.</span>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
};

export default RegisterTDMU;
