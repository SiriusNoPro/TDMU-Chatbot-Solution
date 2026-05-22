import React, { useEffect, useMemo, useState } from "react";
import { identityApi } from "../../../../../services/api";
import { notifyError, notifyInfo, notifySuccess } from "../../../../../utils/feedback";
import "../AdminWorkspace.css";

const SearchIcon = () => (
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
    <circle cx="11" cy="11" r="7" />
    <line x1="21" y1="21" x2="16.65" y2="16.65" />
  </svg>
);

const normalize = (value) => String(value || "").trim().toLowerCase();

const AdminPermissionsConnected = () => {
  const [users, setUsers] = useState([]);
  const [roles, setRoles] = useState([]);
  const [permissions, setPermissions] = useState([]);
  const [rolePermissions, setRolePermissions] = useState([]);
  const [status, setStatus] = useState("");
  const [search, setSearch] = useState("");

  useEffect(() => {
    Promise.all([
      identityApi.users(),
      identityApi.roles(),
      identityApi.permissions(),
      identityApi.rolePermissions(),
    ])
      .then(([userResult, roleResult, permissionResult, rolePermissionResult]) => {
        setUsers(userResult);
        setRoles(roleResult);
        setPermissions(permissionResult);
        setRolePermissions(rolePermissionResult);
        notifyInfo(`Đã tải ${userResult.length} người dùng, ${roleResult.length} vai trò.`, "Phân quyền đã sẵn sàng");
      })
      .catch((error) => {
        const message = error.message || "Không tải được phân quyền.";
        setStatus(message);
        notifyError(message, "Tải phân quyền thất bại");
      });
  }, []);

  const activeUsers = useMemo(() => users.filter((user) => user.active).length, [users]);

  const filteredUsers = useMemo(() => {
    const needle = normalize(search);
    return users.filter((user) => !needle || normalize(`${user.username} ${user.displayName} ${user.email} ${user.roleCode}`).includes(needle));
  }, [search, users]);

  const updateRole = async (userId, roleCode) => {
    try {
      const updated = await identityApi.updateUserRole(userId, roleCode);
      setUsers((current) => current.map((user) => (user.id === userId ? updated : user)));
      setStatus("Đã cập nhật vai trò.");
      notifySuccess(`Đã cập nhật vai trò sang ${roleCode}.`, "Cập nhật vai trò thành công");
    } catch (error) {
      const message = error.message || "Không cập nhật được vai trò.";
      setStatus(message);
      notifyError(message, "Cập nhật vai trò thất bại");
    }
  };

  return (
    <div className="admin-workspace">
      <section className="admin-workspace__hero">
        <div className="admin-workspace__heading">
          <div className="admin-workspace__eyebrow">Access Control</div>
          <h1 className="admin-workspace__title">Phân quyền</h1>
          <p className="admin-workspace__subtitle">
            Bảng phân quyền đã được làm lại theo kiểu workspace chuyên nghiệp hơn: mật độ dữ liệu cao hơn, role selector gọn hơn và ma trận quyền được tách thành panel riêng để dễ quét.
          </p>
        </div>
        <div className="admin-workspace__actions">
          <button className="admin-btn admin-btn--ghost" type="button" onClick={() => window.location.reload()}>Tải lại trang</button>
        </div>
      </section>

      <section className="admin-toolbar">
        <div className="admin-toolbar__left">
          <div className="admin-search-wrap">
            <SearchIcon />
            <input className="admin-search" value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Tìm username, email, vai trò..." />
          </div>
          <div className="admin-chip-group">
            <span className="admin-chip admin-chip--active">{filteredUsers.length} tài khoản</span>
            <span className="admin-chip">{roles.length} vai trò</span>
          </div>
        </div>
      </section>

      <section className="admin-stats">
        <div className="admin-stat"><div className="admin-stat__label">Tổng tài khoản</div><div className="admin-stat__value">{users.length}</div><div className="admin-stat__meta">Người dùng toàn hệ thống</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Vai trò</div><div className="admin-stat__value">{roles.length}</div><div className="admin-stat__meta">Role có thể gán</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Đang hoạt động</div><div className="admin-stat__value">{activeUsers}</div><div className="admin-stat__meta">Tài khoản active</div></div>
        <div className="admin-stat"><div className="admin-stat__label">Permissions</div><div className="admin-stat__value">{permissions.length}</div><div className="admin-stat__meta">Tổng quyền hệ thống</div></div>
      </section>

      {status && <div className="admin-alert">{status}</div>}

      <section className="admin-grid">
        <div className="admin-card">
          <div className="admin-card__header">
            <div>
              <h2 className="admin-card__title">Người dùng & vai trò</h2>
              <p className="admin-card__subtitle">Bảng đã được làm dày và rõ cột để việc soát email, role, trạng thái không còn rời rạc.</p>
            </div>
          </div>
          <div className="admin-list-table">
            <div className="admin-list-table__head" style={{ gridTemplateColumns: "minmax(0,2fr) minmax(0,1.6fr) 160px 120px" }}>
              <div>Tài khoản</div>
              <div>Email</div>
              <div>Vai trò</div>
              <div>Trạng thái</div>
            </div>
            <div className="admin-list-table__body admin-table-scroll">
              {filteredUsers.map((user) => (
                <div className="admin-list-table__row" key={user.id} style={{ gridTemplateColumns: "minmax(0,2fr) minmax(0,1.6fr) 160px 120px", cursor: "default" }}>
                  <div>
                    <div className="admin-row-title">{user.username || user.externalId}</div>
                    <div className="admin-row-subtitle">{user.displayName || "Chưa có tên hiển thị"}</div>
                  </div>
                  <div className="admin-row-subtitle" style={{ marginTop: 0 }}>{user.email || "-"}</div>
                  <div>
                    <select className="admin-user-role" value={user.roleCode} onChange={(event) => updateRole(user.id, event.target.value)}>
                      {roles.map((role) => <option key={role.code} value={role.code}>{role.name}</option>)}
                    </select>
                  </div>
                  <div>
                    <span className={`admin-pill admin-pill--${user.active ? "green" : "red"}`}>{user.active ? "Active" : "Inactive"}</span>
                  </div>
                </div>
              ))}
              {!filteredUsers.length && <div className="admin-empty">Không có tài khoản phù hợp với từ khóa tìm kiếm.</div>}
            </div>
          </div>
        </div>

        <div className="admin-detail">
          <div className="admin-card admin-card--pad admin-card--soft">
            <div className="admin-workspace__eyebrow">Permission catalog</div>
            <h2 className="admin-card__title" style={{ marginBottom: 12 }}>Danh sách quyền</h2>
            <div className="admin-tag-cloud">
              {permissions.map((permission) => <span className="admin-pill admin-pill--gray" key={permission.id}>{permission.code}</span>)}
              {!permissions.length && <div className="admin-empty" style={{ paddingInline: 0 }}>Chưa có permission.</div>}
            </div>
          </div>

          <div className="admin-card admin-card--pad">
            <h3 className="admin-card__title" style={{ marginBottom: 12 }}>Ma trận phân quyền</h3>
            <div className="admin-matrix admin-scroll" style={{ maxHeight: 460 }}>
              {rolePermissions.map((item) => (
                <div className="admin-matrix__row" key={item.role.code}>
                  <div>
                    <div className="admin-row-title" style={{ fontSize: 14 }}>{item.role.name}</div>
                    <div className="admin-row-subtitle">{item.role.code}</div>
                  </div>
                  <div className="admin-tag-cloud">
                    {item.permissions.map((permission) => <span className="admin-pill admin-pill--purple" key={`${item.role.code}-${permission.id}`}>{permission.code}</span>)}
                  </div>
                </div>
              ))}
              {!rolePermissions.length && <div className="admin-empty" style={{ paddingInline: 0 }}>Chưa có ma trận quyền.</div>}
            </div>
          </div>
        </div>
      </section>
    </div>
  );
};

export default AdminPermissionsConnected;
