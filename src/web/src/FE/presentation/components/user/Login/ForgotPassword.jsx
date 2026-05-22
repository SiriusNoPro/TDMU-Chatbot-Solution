import React, { useState } from 'react';
import './ForgotPassword.css';
import { Link } from 'react-router-dom';
import { APP_ROUTES } from '../../../../../utils/appRoutes';
import { identityApi } from '../../../../../services/api';
import { notifyError, notifySuccess, notifyWarning } from '../../../../../utils/feedback';

const Icons = {
  mail: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d="M4 4h16c1.1 0 2 .9 2 2v12c0 1.1-.9 2-2 2H4c-1.1 0-2-.9-2-2V6c0-1.1.9-2 2-2z" />
      <polyline points="22,6 12,13 2,6" />
    </svg>
  ),
  arrowRight: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <line x1="5" y1="12" x2="19" y2="12" />
      <polyline points="12 5 19 12 12 19" />
    </svg>
  ),
  arrowLeft: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <line x1="19" y1="12" x2="5" y2="12" />
      <polyline points="12 19 5 12 12 5" />
    </svg>
  ),
  shield: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z" />
    </svg>
  ),
  question: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <circle cx="12" cy="12" r="10" />
      <path d="M9.09 9a3 3 0 0 1 5.83 1c0 2-3 3-3 3" />
      <line x1="12" y1="17" x2="12.01" y2="17" />
    </svg>
  ),
  sparkles: (
    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d="M12 3l1.912 5.813a2 2 0 001.275 1.275L21 12l-5.813 1.912a2 2 0 00-1.275 1.275L12 21l-1.912-5.813a2 2 0 00-1.275-1.275L3 12l5.813-1.912a2 2 0 001.275-1.275L12 3z" />
    </svg>
  ),
};

const ForgotPassword = () => {
  const [usernameOrEmail, setUsernameOrEmail] = useState('');
  const [status, setStatus] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const handleSubmit = async (event) => {
    event.preventDefault();
    if (!usernameOrEmail.trim()) {
      const message = 'Vui lòng nhập email hoặc tài khoản cần khôi phục mật khẩu.';
      setStatus(message);
      notifyWarning(message, 'Thiếu thông tin');
      return;
    }

    setSubmitting(true);
    setStatus('');

    try {
      const result = await identityApi.forgotPassword({ usernameOrEmail });
      const message = result?.resetToken ? `Reset token: ${result.resetToken}` : 'Đã gửi yêu cầu đặt lại mật khẩu.';
      setStatus(message);
      notifySuccess('Yêu cầu đặt lại mật khẩu đã được gửi thành công.', 'Gửi yêu cầu thành công');
    } catch (error) {
      const message = error.message || 'Không thể tạo yêu cầu đặt lại mật khẩu.';
      setStatus(message);
      notifyError(message, 'Khôi phục mật khẩu thất bại');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="forgot-wrapper">
      <div className="forgot-left">
        <div className="forgot-left__bg-image"></div>
        <div className="forgot-left__bg-gradient"></div>

        <div className="forgot-left__content">
          <div className="forgot-tag">Trí tuệ nhân tạo TDMU</div>

          <h1 className="forgot-hero__title">
            Khôi phục quyền truy cập một cách an toàn.
          </h1>

          <p className="forgot-hero__desc">
            Hệ thống hỗ trợ đặt lại mật khẩu nhanh chóng để bạn tiếp tục tra cứu học vụ, sử dụng bản đồ khuôn viên và quản lý các yêu cầu hỗ trợ.
          </p>

          <div className="forgot-feature-chips">
            <span>Bảo mật thông tin</span>
            <span>Khôi phục tài khoản</span>
            <span>Hỗ trợ liên hệ</span>
          </div>

          <div className="forgot-stats">
            <div className="stat-item">
              <h3>24/7</h3>
              <p>HỖ TRỢ TRỰC TUYẾN</p>
            </div>
            <div className="stat-item">
              <h3>1 biểu mẫu</h3>
              <p>KHỞI TẠO YÊU CẦU NHANH</p>
            </div>
          </div>

          <div className="forgot-security-card">
            <div className="security-icon">{Icons.shield}</div>
            <div className="security-text">
              <h4>An toàn &amp; bảo mật</h4>
              <p>Dữ liệu khôi phục được xử lý trong luồng kiểm soát riêng để giảm thao tác dư cho người dùng.</p>
            </div>
          </div>

          <div className="forgot-footer-left">
            © 2024 Thu Dau Mot University. All Intellectual Rights Reserved.
          </div>
        </div>
      </div>

      <div className="forgot-right">
        <div className="forgot-top-branding">
          <span className="branding-text">TDMU AI Chatbot</span>
          <div className="branding-icon">{Icons.sparkles}</div>
        </div>

        <div className="forgot-form-shell">
          <div className="forgot-form-container">
            <div className="forgot-header">
              <h1>Quên mật khẩu</h1>
              <p>Nhập email hoặc tài khoản đã liên kết để nhận hướng dẫn đặt lại mật khẩu.</p>
            </div>

            <form className="forgot-form" onSubmit={handleSubmit}>
              <div className="form-group">
                <label>Email công vụ</label>
                <div className="input-wrapper">
                  <span className="input-icon">{Icons.mail}</span>
                  <input type="email" placeholder="example@tdmu.edu.vn" value={usernameOrEmail} onChange={(event) => setUsernameOrEmail(event.target.value)} />
                </div>
                <span className="helper-text">
                  * Vui lòng sử dụng địa chỉ email đã được liên kết với tài khoản TDMU của bạn.
                </span>
              </div>

              <button type="submit" className="btn-primary-forgot" disabled={submitting}>
                {submitting ? 'Đang gửi...' : 'Gửi liên kết đặt lại mật khẩu'}
                <span className="btn-icon">{Icons.arrowRight}</span>
              </button>

              {status && <p className="helper-text helper-text--status">{status}</p>}

              <Link to={APP_ROUTES.login} className="back-to-login">
                <span className="btn-icon">{Icons.arrowLeft}</span>
                Quay lại đăng nhập
              </Link>

              <div className="help-box">
                <div className="help-icon">{Icons.question}</div>
                <div className="help-text">
                  <h4>Bạn gặp khó khăn?</h4>
                  <p>Nếu bạn không nhận được email, hãy kiểm tra hòm thư rác hoặc liên hệ với <Link to={APP_ROUTES.contact}>bộ phận CNTT</Link> để được hỗ trợ.</p>
                </div>
              </div>
            </form>
          </div>

          <div className="forgot-support-strip">
            <div className="forgot-support-card">
              <strong>Mẹo nhanh</strong>
              <span>Kiểm tra đúng email đăng ký và đảm bảo không có khoảng trắng khi nhập thông tin.</span>
            </div>
            <div className="forgot-support-card">
              <strong>Chưa nhận được phản hồi?</strong>
              <span><Link to={APP_ROUTES.support}>Gửi ticket hỗ trợ</Link> để bộ phận phụ trách kiểm tra thủ công.</span>
            </div>
          </div>
        </div>

        <div className="forgot-footer-right">
          <Link to={APP_ROUTES.privacy}>Chính sách bảo mật</Link>
          <Link to={APP_ROUTES.terms}>Điều khoản sử dụng</Link>
        </div>
      </div>
    </div>
  );
};

export default ForgotPassword;
