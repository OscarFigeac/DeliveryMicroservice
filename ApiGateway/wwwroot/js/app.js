(() => {
    const state = {
        token: sessionStorage.getItem("dm_token") || null,
        user: JSON.parse(sessionStorage.getItem("dm_user") || "null"),
        orders: [],
        depots: [],
        vehicles: [],
        apiKeys: [],
        users: []
    };

    async function apiFetch(url, options = {}) {
        const headers = {
            "Content-Type": "application/json",
            ...(options.headers || {})
        };

        if (state.token && !options.skipAuth) {
            headers["Authorization"] = `Bearer ${state.token}`;
        }

        const response = await fetch(url, { ...options, headers });

        if (response.status === 204) {
            return null;
        }

        const text = await response.text();
        let data = null;
        try {
            data = text ? JSON.parse(text) : null;
        } catch {
            data = text;
        }

        if (!response.ok) {
            let validationMsg = "";
            if (data?.errors && typeof data.errors === "object") {
                validationMsg = Object.values(data.errors).flat().join(" ");
            }
            const detail = validationMsg || data?.detail || data?.title || (typeof data === "string" && data) || `Request failed (${response.status})`;
            throw new Error(detail);
        }

        return data;
    }

    function showAlert(message, type = "danger") {
        const container = document.getElementById("alertContainer");
        if (!container) return;
        const wrapper = document.createElement("div");
        wrapper.className = `alert alert-${type} alert-dismissible fade show shadow-sm`;
        wrapper.innerHTML = `
            <span>${escapeHtml(message)}</span>
            <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
        `;
        container.innerHTML = "";
        container.appendChild(wrapper);
    }

    function escapeHtml(value) {
        return String(value ?? "")
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;");
    }

    function closeModal(modalId) {
        const el = document.getElementById(modalId);
        if (!el) return;
        const instance = bootstrap.Modal.getInstance(el);
        if (instance) instance.hide();
    }

    function setSession(token, user) {
        state.token = token;
        state.user = user;
        if (token && user) {
            sessionStorage.setItem("dm_token", token);
            sessionStorage.setItem("dm_user", JSON.stringify(user));
        } else {
            sessionStorage.removeItem("dm_token");
            sessionStorage.removeItem("dm_user");
        }
        syncViewState();
    }

    function isAdmin() {
        return state.user && String(state.user.role).toLowerCase() === "admin";
    }

    function syncViewState() {
        const isLoggedIn = Boolean(state.token && state.user);
        document.getElementById("authView")?.classList.toggle("d-none", isLoggedIn);
        document.getElementById("dashboardView")?.classList.toggle("d-none", !isLoggedIn);

        const sessionBar = document.getElementById("userSessionBar");
        if (isLoggedIn) {
            sessionBar?.classList.remove("d-none");
            sessionBar?.classList.add("d-flex");
            document.getElementById("navUsername").textContent = state.user.username;
            document.getElementById("navUserRole").textContent = state.user.role;
            document.getElementById("adminAddStaffBtn")?.classList.toggle("d-none", !isAdmin());
            document.getElementById("staffActionsHeader").textContent = isAdmin() ? "Actions" : "";
            loadAllDashboardData();
        } else {
            sessionBar?.classList.add("d-none");
            sessionBar?.classList.remove("d-flex");
        }
    }

    async function loadAllDashboardData() {
        try {
            const [orders, depots, vehicles, apiKeys, users] = await Promise.all([
                apiFetch("/api/orders"),
                apiFetch("/api/depots"),
                apiFetch("/api/vehicles"),
                apiFetch("/api/auth/apikeys"),
                apiFetch("/api/auth/users")
            ]);

            state.orders = orders || [];
            state.depots = depots || [];
            state.vehicles = vehicles || [];
            state.apiKeys = apiKeys || [];
            state.users = users || [];

            renderKpis();
            renderOrders();
            renderDepots();
            renderVehicles();
            renderApiKeys();
            renderUsers();
            populateDropdowns();
        } catch (err) {
            showAlert(`Failed to load operations data: ${err.message}`);
        }
    }

    function renderKpis() {
        document.getElementById("kpiTotalOrders").textContent = state.orders.length;
        document.getElementById("kpiPendingOrders").textContent = state.orders.filter(o => o.status === "Pending").length;
        document.getElementById("kpiAvailableVehicles").textContent = state.vehicles.filter(v => v.status === "Available").length;
        document.getElementById("kpiTotalDepots").textContent = state.depots.length;
    }

    function getOrderBadge(status) {
        if (status === "Delivered") return `<span class="badge text-bg-success">Delivered</span>`;
        if (status === "Assigned") return `<span class="badge text-bg-primary">Assigned</span>`;
        return `<span class="badge text-bg-warning text-dark">Pending</span>`;
    }

    function getVehicleBadge(status) {
        if (status === "Available") return `<span class="badge text-bg-success">Available</span>`;
        if (status === "InTransit") return `<span class="badge text-bg-primary">InTransit</span>`;
        return `<span class="badge text-bg-danger">OutOfService</span>`;
    }

    function renderOrders() {
        const tbody = document.getElementById("ordersTableBody");
        if (!state.orders.length) {
            tbody.innerHTML = `<tr><td colspan="7" class="text-center py-4 text-muted">No shipment orders found.</td></tr>`;
            return;
        }

        tbody.innerHTML = state.orders.map(order => {
            const vehicle = state.vehicles.find(v => v.id === order.assignedVehicleId);
            const vehicleLabel = vehicle
                ? `<span class="badge text-bg-light border text-dark font-monospace">${escapeHtml(vehicle.carReg)}</span>`
                : (order.assignedVehicleId ? `#${order.assignedVehicleId}` : `<span class="text-muted small">Unassigned</span>`);

            return `
                <tr>
                    <td class="font-monospace fw-semibold">${escapeHtml(order.trackingCode)}</td>
                    <td>${escapeHtml(order.recipientName)}</td>
                    <td class="small">${escapeHtml(order.destinationAddress)}</td>
                    <td>${Number(order.weightKg).toLocaleString()} kg</td>
                    <td>${getOrderBadge(order.status)}</td>
                    <td>${vehicleLabel}</td>
                    <td class="text-end text-nowrap">
                        <button class="btn btn-outline-secondary btn-sm" title="View Checkpoints" onclick="appActions.openTimeline(${order.id})">
                            <i class="bi bi-clock-history"></i>
                        </button>
                        ${order.status === "Pending" ? `
                            <button class="btn btn-outline-primary btn-sm" title="Assign Vehicle" onclick="appActions.openAssignModal(${order.id})">
                                <i class="bi bi-truck"></i> Dispatch
                            </button>` : ""}
                        ${order.status !== "Delivered" ? `
                            <button class="btn btn-outline-dark btn-sm" title="Add Checkpoint" onclick="appActions.openCheckpointModal(${order.id})">
                                <i class="bi bi-geo-alt"></i>
                            </button>
                            <button class="btn btn-outline-success btn-sm" title="Mark Delivered" onclick="appActions.deliverOrder(${order.id})">
                                <i class="bi bi-check2-circle"></i>
                            </button>` : ""}
                        <button class="btn btn-outline-danger btn-sm" title="Delete Order" onclick="appActions.deleteOrder(${order.id})">
                            <i class="bi bi-trash"></i>
                        </button>
                    </td>
                </tr>
            `;
        }).join("");
    }

    function renderDepots() {
        const tbody = document.getElementById("depotsTableBody");
        if (!state.depots.length) {
            tbody.innerHTML = `<tr><td colspan="5" class="text-center py-3 text-muted">No depots configured.</td></tr>`;
            return;
        }

        tbody.innerHTML = state.depots.map(d => `
            <tr>
                <td class="font-monospace fw-semibold">${escapeHtml(d.code)}</td>
                <td>${escapeHtml(d.name)}</td>
                <td>${escapeHtml(d.city)}</td>
                <td><span class="badge text-bg-secondary">${d.vehicleCount}</span></td>
                <td class="text-end">
                    <button class="btn btn-outline-danger btn-sm" onclick="appActions.deleteDepot(${d.id})">
                        <i class="bi bi-trash"></i>
                    </button>
                </td>
            </tr>
        `).join("");
    }

    function renderVehicles() {
        const tbody = document.getElementById("vehiclesTableBody");
        if (!state.vehicles.length) {
            tbody.innerHTML = `<tr><td colspan="5" class="text-center py-3 text-muted">No vehicles registered.</td></tr>`;
            return;
        }

        tbody.innerHTML = state.vehicles.map(v => `
            <tr>
                <td class="font-monospace fw-semibold">${escapeHtml(v.carReg)}</td>
                <td><span class="badge text-bg-light border text-dark font-monospace">${escapeHtml(v.depotCode || `#${v.depotId}`)}</span></td>
                <td>${Number(v.maxLoadKg).toLocaleString()} kg</td>
                <td>${getVehicleBadge(v.status)}</td>
                <td class="text-end text-nowrap">
                    <select class="form-select form-select-sm d-inline-block w-auto me-1" onchange="appActions.changeVehicleStatus(${v.id}, this.value)">
                        <option value="Available" ${v.status === "Available" ? "selected" : ""}>Available</option>
                        <option value="InTransit" ${v.status === "InTransit" ? "selected" : ""}>InTransit</option>
                        <option value="OutOfService" ${v.status === "OutOfService" ? "selected" : ""}>OutOfService</option>
                    </select>
                    <button class="btn btn-outline-danger btn-sm" onclick="appActions.deleteVehicle(${v.id})">
                        <i class="bi bi-trash"></i>
                    </button>
                </td>
            </tr>
        `).join("");
    }

    function renderApiKeys() {
        const tbody = document.getElementById("apiKeysTableBody");
        if (!state.apiKeys.length) {
            tbody.innerHTML = `<tr><td colspan="4" class="text-center py-3 text-muted">No partner API keys issued yet.</td></tr>`;
            return;
        }

        tbody.innerHTML = state.apiKeys.map(k => `
            <tr>
                <td class="fw-medium">${escapeHtml(k.partnerName)}</td>
                <td class="small">${new Date(k.expiresAt).toLocaleDateString()}</td>
                <td>
                    ${k.isRevoked
                ? `<span class="badge text-bg-danger">Revoked</span>`
                : `<span class="badge text-bg-success">Active</span>`}
                </td>
                <td class="text-end text-nowrap">
                    ${!k.isRevoked ? `
                        <button class="btn btn-outline-warning btn-sm text-dark" onclick="appActions.revokeApiKey(${k.id}, '${escapeHtml(k.partnerName)}')">
                            Revoke
                        </button>` : ""}
                    <button class="btn btn-outline-danger btn-sm" onclick="appActions.deleteApiKey(${k.id})">
                        <i class="bi bi-trash"></i>
                    </button>
                </td>
            </tr>
        `).join("");
    }

    function renderUsers() {
        const tbody = document.getElementById("usersTableBody");
        const admin = isAdmin();

        tbody.innerHTML = state.users.map(u => {
            const roleCell = admin
                ? `<select class="form-select form-select-sm w-auto" onchange="appActions.changeUserRole(${u.id}, this.value, ${u.is2faEnabled})">
                        <option value="Driver" ${u.role === "Driver" ? "selected" : ""}>Driver</option>
                        <option value="Dispatcher" ${u.role === "Dispatcher" ? "selected" : ""}>Dispatcher</option>
                        <option value="Admin" ${u.role === "Admin" ? "selected" : ""}>Admin</option>
                   </select>`
                : `<span class="badge text-bg-secondary">${escapeHtml(u.role)}</span>`;

            const actionCell = admin && u.id !== state.user.id
                ? `<td class="text-end">
                        <button class="btn btn-outline-danger btn-sm" onclick="appActions.deleteUser(${u.id})">
                            <i class="bi bi-trash"></i>
                        </button>
                   </td>`
                : `<td></td>`;

            return `
                <tr>
                    <td>${u.id}</td>
                    <td class="fw-medium">${escapeHtml(u.username)}</td>
                    <td>${roleCell}</td>
                    <td>${u.is2faEnabled ? `<span class="text-success small fw-semibold">Enabled</span>` : `<span class="text-muted small">Off</span>`}</td>
                    ${actionCell}
                </tr>
            `;
        }).join("");
    }

    function populateDropdowns() {
        const depotSelect = document.getElementById("vehicleDepotSelect");
        depotSelect.innerHTML = state.depots.length
            ? state.depots.map(d => `<option value="${d.id}">${escapeHtml(d.code)} — ${escapeHtml(d.name)}</option>`).join("")
            : `<option value="">Create a depot first</option>`;
    }

    document.querySelectorAll(".toggle-password-btn").forEach(btn => {
        btn.addEventListener("click", () => {
            const input = document.getElementById(btn.dataset.target);
            const icon = btn.querySelector("i");
            if (!input || !icon) return;
            const isHidden = input.type === "password";
            input.type = isHidden ? "text" : "password";
            icon.className = isHidden ? "bi bi-eye-slash" : "bi bi-eye";
        });
    });

    document.getElementById("registerModal")?.addEventListener("show.bs.modal", () => {
        document.getElementById("registerModalError")?.classList.add("d-none");
    });

    document.getElementById("adminCreateUserModal")?.addEventListener("show.bs.modal", () => {
        document.getElementById("adminCreateUserError")?.classList.add("d-none");
    });

    document.getElementById("publicTrackForm").addEventListener("submit", async (e) => {
        e.preventDefault();
        const code = document.getElementById("publicTrackingInput").value.trim();
        const resultDiv = document.getElementById("publicTrackResult");

        try {
            const order = await apiFetch(`/api/orders/track/${encodeURIComponent(code)}`, { skipAuth: true });
            const checkpointsHtml = (order.checkpoints || []).map(cp => `
                <div class="timeline-item">
                    <div class="fw-semibold small">${escapeHtml(cp.location)}</div>
                    <div class="text-muted small">${escapeHtml(cp.statusNote)}</div>
                    <div class="text-secondary" style="font-size: 0.75rem;">${new Date(cp.timestamp).toLocaleString()}</div>
                </div>
            `).join("");

            resultDiv.innerHTML = `
                <div class="border rounded p-3 bg-white">
                    <div class="d-flex justify-content-between align-items-center mb-2">
                        <span class="font-monospace fw-bold">${escapeHtml(order.trackingCode)}</span>
                        ${getOrderBadge(order.status)}
                    </div>
                    <div class="small text-muted mb-3">
                        <strong>Recipient:</strong> ${escapeHtml(order.recipientName)} &bull;
                        <strong>Destination:</strong> ${escapeHtml(order.destinationAddress)} (${order.weightKg} kg)
                    </div>
                    <div class="mt-2">${checkpointsHtml || `<span class="text-muted small">No checkpoints recorded.</span>`}</div>
                </div>
            `;
        } catch (err) {
            resultDiv.innerHTML = `<div class="alert alert-warning mb-0 small">${escapeHtml(err.message)}</div>`;
        }
    });

    document.getElementById("loginForm").addEventListener("submit", async (e) => {
        e.preventDefault();
        try {
            const payload = {
                username: document.getElementById("loginUsername").value.trim(),
                password: document.getElementById("loginPassword").value,
                twoFactorCode: document.getElementById("login2faCode").value.trim() || null
            };
            const data = await apiFetch("/api/auth/login", {
                method: "POST",
                body: JSON.stringify(payload),
                skipAuth: true
            });
            document.getElementById("alertContainer").innerHTML = "";
            setSession(data.token, data.user);
        } catch (err) {
            showAlert(err.message);
        }
    });

    document.getElementById("registerForm").addEventListener("submit", async (e) => {
        e.preventDefault();
        const errorBox = document.getElementById("registerModalError");
        errorBox?.classList.add("d-none");
        try {
            const payload = {
                username: document.getElementById("regUsername").value.trim(),
                password: document.getElementById("regPassword").value,
                role: "Driver",
                is2faEnabled: document.getElementById("reg2fa").checked
            };
            const created = await apiFetch("/api/auth/register", {
                method: "POST",
                body: JSON.stringify(payload),
                skipAuth: true
            });
            closeModal("registerModal");
            e.target.reset();
            const secretNote = created.setupSecretKey ? ` Save your 2FA Secret Key: ${created.setupSecretKey}` : "";
            showAlert(`Account '${created.username}' created successfully.${secretNote}`, "success");
        } catch (err) {
            if (errorBox) {
                errorBox.textContent = err.message;
                errorBox.classList.remove("d-none");
            } else {
                showAlert(err.message);
            }
        }
    });

    document.getElementById("adminCreateUserForm").addEventListener("submit", async (e) => {
        e.preventDefault();
        const errorBox = document.getElementById("adminCreateUserError");
        errorBox?.classList.add("d-none");
        try {
            const payload = {
                username: document.getElementById("adminRegUsername").value.trim(),
                password: document.getElementById("adminRegPassword").value,
                role: document.getElementById("adminRegRole").value,
                is2faEnabled: document.getElementById("adminReg2fa").checked
            };
            const created = await apiFetch("/api/auth/register", {
                method: "POST",
                body: JSON.stringify(payload)
            });
            closeModal("adminCreateUserModal");
            e.target.reset();
            const secretNote = created.setupSecretKey ? ` 2FA Secret Key: ${created.setupSecretKey}` : "";
            showAlert(`Staff account '${created.username}' (${created.role}) created.${secretNote}`, "success");
            await loadAllDashboardData();
        } catch (err) {
            if (errorBox) {
                errorBox.textContent = err.message;
                errorBox.classList.remove("d-none");
            } else {
                showAlert(err.message);
            }
        }
    });

    document.getElementById("createOrderForm").addEventListener("submit", async (e) => {
        e.preventDefault();
        try {
            await apiFetch("/api/orders", {
                method: "POST",
                body: JSON.stringify({
                    recipientName: document.getElementById("orderRecipient").value.trim(),
                    destinationAddress: document.getElementById("orderAddress").value.trim(),
                    weightKg: parseFloat(document.getElementById("orderWeight").value)
                })
            });
            closeModal("createOrderModal");
            e.target.reset();
            showAlert("Shipment order registered.", "success");
            await loadAllDashboardData();
        } catch (err) {
            showAlert(err.message);
        }
    });

    document.getElementById("assignVehicleForm").addEventListener("submit", async (e) => {
        e.preventDefault();
        const orderId = document.getElementById("assignOrderId").value;
        const vehicleId = document.getElementById("assignVehicleSelect").value;
        try {
            await apiFetch(`/api/orders/${orderId}/assign/${vehicleId}`, { method: "PUT" });
            closeModal("assignVehicleModal");
            showAlert("Vehicle assigned and marked InTransit.", "success");
            await loadAllDashboardData();
        } catch (err) {
            closeModal("assignVehicleModal");
            showAlert(err.message);
        }
    });

    document.getElementById("checkpointForm").addEventListener("submit", async (e) => {
        e.preventDefault();
        try {
            await apiFetch("/api/checkpoints", {
                method: "POST",
                body: JSON.stringify({
                    orderId: parseInt(document.getElementById("cpOrderId").value, 10),
                    location: document.getElementById("cpLocation").value.trim(),
                    statusNote: document.getElementById("cpNote").value.trim()
                })
            });
            closeModal("checkpointModal");
            e.target.reset();
            showAlert("Transit checkpoint added.", "success");
            await loadAllDashboardData();
        } catch (err) {
            showAlert(err.message);
        }
    });

    document.getElementById("createDepotForm").addEventListener("submit", async (e) => {
        e.preventDefault();
        try {
            await apiFetch("/api/depots", {
                method: "POST",
                body: JSON.stringify({
                    name: document.getElementById("depotName").value.trim(),
                    city: document.getElementById("depotCity").value.trim(),
                    code: document.getElementById("depotCode").value.trim()
                })
            });
            closeModal("createDepotModal");
            e.target.reset();
            showAlert("Depot added.", "success");
            await loadAllDashboardData();
        } catch (err) {
            showAlert(err.message);
        }
    });

    document.getElementById("createVehicleForm").addEventListener("submit", async (e) => {
        e.preventDefault();
        try {
            await apiFetch("/api/vehicles", {
                method: "POST",
                body: JSON.stringify({
                    carReg: document.getElementById("vehicleReg").value.trim(),
                    maxLoadKg: parseFloat(document.getElementById("vehicleLoad").value),
                    depotId: parseInt(document.getElementById("vehicleDepotSelect").value, 10)
                })
            });
            closeModal("createVehicleModal");
            e.target.reset();
            showAlert("Vehicle registered.", "success");
            await loadAllDashboardData();
        } catch (err) {
            showAlert(err.message);
        }
    });

    document.getElementById("createApiKeyForm").addEventListener("submit", async (e) => {
        e.preventDefault();
        try {
            const created = await apiFetch("/api/auth/apikeys", {
                method: "POST",
                body: JSON.stringify({
                    partnerName: document.getElementById("partnerName").value.trim(),
                    expiresInDays: parseInt(document.getElementById("partnerDays").value, 10)
                })
            });
            closeModal("createApiKeyModal");
            e.target.reset();
            document.getElementById("newApiKeyValue").textContent = created.rawApiKey;
            document.getElementById("newApiKeyBanner").classList.remove("d-none");
            await loadAllDashboardData();
        } catch (err) {
            showAlert(err.message);
        }
    });

    window.appActions = {
        openAssignModal(orderId) {
            const order = state.orders.find(o => o.id === orderId);
            if (!order) return;
            document.getElementById("assignOrderId").value = order.id;
            document.getElementById("assignOrderSummary").textContent =
                `Order ${order.trackingCode} — ${order.weightKg} kg to ${order.destinationAddress}`;

            const select = document.getElementById("assignVehicleSelect");
            select.innerHTML = state.vehicles.map(v =>
                `<option value="${v.id}">${escapeHtml(v.carReg)} (${v.maxLoadKg} kg max — ${escapeHtml(v.status)})</option>`
            ).join("");

            new bootstrap.Modal(document.getElementById("assignVehicleModal")).show();
        },

        openCheckpointModal(orderId) {
            document.getElementById("cpOrderId").value = orderId;
            new bootstrap.Modal(document.getElementById("checkpointModal")).show();
        },

        openTimeline(orderId) {
            const order = state.orders.find(o => o.id === orderId);
            if (!order) return;
            document.getElementById("timelineModalTitle").textContent = `Checkpoints — ${order.trackingCode}`;
            const body = document.getElementById("timelineModalBody");
            body.innerHTML = (order.checkpoints || []).map(cp => `
                <div class="timeline-item">
                    <div class="fw-semibold">${escapeHtml(cp.location)}</div>
                    <div class="text-muted small">${escapeHtml(cp.statusNote)}</div>
                    <div class="text-secondary small">${new Date(cp.timestamp).toLocaleString()}</div>
                </div>
            `).join("") || `<p class="text-muted mb-0">No checkpoints recorded.</p>`;
            new bootstrap.Modal(document.getElementById("timelineModal")).show();
        },

        async deliverOrder(orderId) {
            try {
                await apiFetch(`/api/orders/${orderId}/deliver`, { method: "PATCH" });
                showAlert("Order marked Delivered and vehicle freed.", "success");
                await loadAllDashboardData();
            } catch (err) {
                showAlert(err.message);
            }
        },

        async deleteOrder(orderId) {
            if (!confirm("Delete this shipment order?")) return;
            try {
                await apiFetch(`/api/orders/${orderId}`, { method: "DELETE" });
                showAlert("Order deleted.", "info");
                await loadAllDashboardData();
            } catch (err) {
                showAlert(err.message);
            }
        },

        async deleteDepot(depotId) {
            if (!confirm("Delete this depot and its assigned vehicles?")) return;
            try {
                await apiFetch(`/api/depots/${depotId}`, { method: "DELETE" });
                showAlert("Depot deleted.", "info");
                await loadAllDashboardData();
            } catch (err) {
                showAlert(err.message);
            }
        },

        async changeVehicleStatus(vehicleId, status) {
            try {
                await apiFetch(`/api/vehicles/${vehicleId}/status`, {
                    method: "PATCH",
                    body: JSON.stringify({ status })
                });
                showAlert(`Vehicle status updated to ${status}.`, "success");
                await loadAllDashboardData();
            } catch (err) {
                showAlert(err.message);
            }
        },

        async deleteVehicle(vehicleId) {
            if (!confirm("Delete this vehicle?")) return;
            try {
                await apiFetch(`/api/vehicles/${vehicleId}`, { method: "DELETE" });
                showAlert("Vehicle deleted.", "info");
                await loadAllDashboardData();
            } catch (err) {
                showAlert(err.message);
            }
        },

        async revokeApiKey(keyId, partnerName) {
            try {
                await apiFetch(`/api/auth/apikeys/${keyId}`, {
                    method: "PUT",
                    body: JSON.stringify({ partnerName, isRevoked: true })
                });
                showAlert("Partner API key revoked.", "warning");
                await loadAllDashboardData();
            } catch (err) {
                showAlert(err.message);
            }
        },

        async deleteApiKey(keyId) {
            if (!confirm("Permanently delete this API key record?")) return;
            try {
                await apiFetch(`/api/auth/apikeys/${keyId}`, { method: "DELETE" });
                showAlert("API key deleted.", "info");
                await loadAllDashboardData();
            } catch (err) {
                showAlert(err.message);
            }
        },

        async changeUserRole(userId, role, is2faEnabled) {
            try {
                await apiFetch(`/api/auth/users/${userId}`, {
                    method: "PUT",
                    body: JSON.stringify({ role, is2faEnabled })
                });
                showAlert(`User role updated to ${role}.`, "success");
                await loadAllDashboardData();
            } catch (err) {
                showAlert(err.message);
            }
        },

        async deleteUser(userId) {
            if (!confirm("Delete this user account?")) return;
            try {
                await apiFetch(`/api/auth/users/${userId}`, { method: "DELETE" });
                showAlert("User account deleted.", "info");
                await loadAllDashboardData();
            } catch (err) {
                showAlert(err.message);
            }
        }
    };

    document.getElementById("logoutBtn")?.addEventListener("click", () => setSession(null, null));
    document.getElementById("refreshAllBtn")?.addEventListener("click", loadAllDashboardData);

    syncViewState();
})();