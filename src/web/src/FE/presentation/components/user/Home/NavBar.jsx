import React, { useEffect, useState } from 'react';
import { NavLink, Link, useNavigate } from 'react-router-dom';
import { identityApi } from '../../../../../services/api';
import { APP_ROUTES } from '../../../../../utils/appRoutes';
import { notifyInfo } from '../../../../../utils/feedback';
import './NavBar.css';

const getStoredAuth = () => {
  const storedAuth = localStorage.getItem('tdmu_auth');
  if (!storedAuth) return null;
  try {
    return JSON.parse(storedAuth);
  } catch {
    localStorage.removeItem('tdmu_auth');
    return null;
  }
};

const Navbar = () => {
  const [auth, setAuth] = useState(getStoredAuth);
  const navigate = useNavigate();

  useEffect(() => {
    const syncAuth = () => setAuth(getStoredAuth());
    window.addEventListener('storage', syncAuth);
    return () => window.removeEventListener('storage', syncAuth);
  }, []);

  const handleLogout = async () => {
    try {
      await identityApi.logout({ reason: 'USER_NAVBAR_LOGOUT' });
    } catch {
      // vẫn xóa local session phía client
    } finally {
      localStorage.removeItem('tdmu_auth');
      setAuth(null);
      notifyInfo('Đã đăng xuất khỏi hệ thống.', 'Đăng xuất');
      navigate(APP_ROUTES.login);
    }
  };

  const displayName = auth?.user?.displayName || auth?.user?.email || auth?.user?.username || 'Tài khoản';

  return (
    <nav className={`navbar ${auth ? 'navbar--auth' : ''}`}>
      <div className="navbar__container">
        <div className="navbar__logo">
          <Link to={APP_ROUTES.home} className="navbar__logo-link"><span>TDMU AI</span></Link>
        </div>

        <ul className="navbar__menu">
          <li className="navbar__item"><NavLink to={APP_ROUTES.home} className={({ isActive }) => isActive ? 'navbar__link active' : 'navbar__link'} end>Trang chủ</NavLink></li>
          <li className="navbar__item"><NavLink to={APP_ROUTES.about} className={({ isActive }) => isActive ? 'navbar__link active' : 'navbar__link'}>Giới thiệu</NavLink></li>
          <li className="navbar__item"><NavLink to={APP_ROUTES.faq} className={({ isActive }) => isActive ? 'navbar__link active' : 'navbar__link'}>FAQ &amp; Thủ tục</NavLink></li>
          <li className="navbar__item"><NavLink to={APP_ROUTES.roomLookup} className={({ isActive }) => isActive ? 'navbar__link active' : 'navbar__link'}>Tra cứu phòng</NavLink></li>
          <li className="navbar__item"><NavLink to={APP_ROUTES.map} className={({ isActive }) => isActive ? 'navbar__link active' : 'navbar__link'}>Bản đồ / Tìm đường</NavLink></li>
          <li className="navbar__item"><NavLink to={APP_ROUTES.support} className={({ isActive }) => isActive ? 'navbar__link active' : 'navbar__link'}>Hỗ trợ</NavLink></li>
        </ul>

        <div className="navbar__actions">
          {!auth && (
            <Link to={APP_ROUTES.login}>
              <button className="btn-login">Đăng nhập</button>
            </Link>
          )}
          {auth && (
            <div className="navbar__user">
              <span className="navbar__user-name">{displayName}</span>
              <button className="btn-login" type="button" onClick={handleLogout}>Đăng xuất</button>
            </div>
          )}
          <button className="btn-assistant" type="button" aria-label="Trợ lý" onClick={() => navigate(APP_ROUTES.support)}>
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="currentColor" className="icon-assistant">
              <path fillRule="evenodd" d="M4.804 21.644A6.707 6.707 0 006 21.75a6.721 6.721 0 003.583-1.029c.774.182 1.584.279 2.417.279 5.322 0 9.75-3.97 9.75-9 0-5.03-4.428-9-9.75-9s-9.75 3.97-9.75 9c0 2.409 1.025 4.587 2.674 6.192.232.226.277.428.254.543a3.73 3.73 0 01-.814 1.686.75.75 0 00.44 1.223zM8.25 10.875a1.125 1.125 0 100 2.25 1.125 1.125 0 000-2.25zM10.875 12a1.125 1.125 0 112.25 0 1.125 1.125 0 01-2.25 0zm4.875-1.125a1.125 1.125 0 100 2.25 1.125 1.125 0 000-2.25z" clipRule="evenodd" />
            </svg>
          </button>
        </div>
      </div>
    </nav>
  );
};

export default Navbar;
