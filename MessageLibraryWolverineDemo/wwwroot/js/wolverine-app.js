class WolverineOrderApp {
    constructor() {
        this.baseApiUrl = '/api';
        this.currentOrders = [];
        this.init();
    }

    async init() {
        this.bindEvents();
        await this.loadStatistics();
        await this.loadOrders();
        await this.checkWolverineStatus();
        await this.loadEndpoints();
        this.setupAutoRefresh();

        // Auto-show stats window for testing
        setTimeout(() => {
            const modal = document.getElementById('wolverineStatsModal');
            if (modal) {
                modal.style.display = 'block';
                this.startQueueStatsRefresh();
                console.log('Stats window auto-opened for testing');
            }
        }, 1000);
    }

    bindEvents() {
        // Form submission
        document.getElementById('createOrderForm').addEventListener('submit', (e) => {
            e.preventDefault();
            this.createOrder();
        });

        // Order items
        document.getElementById('addItem').addEventListener('click', () => this.addOrderItem());
        document.addEventListener('click', (e) => {
            if (e.target.closest('.remove-item')) {
                e.target.closest('.order-item').remove();
            }
        });

        // Status filter
        document.getElementById('statusFilter').addEventListener('change', () => this.loadOrders());

        // Refresh buttons
        document.getElementById('refreshOrders').addEventListener('click', () => this.loadOrders());

        // Database controls
        document.getElementById('seedDatabase').addEventListener('click', () => this.seedDatabase());
        document.getElementById('resetDatabase').addEventListener('click', () => this.resetDatabase());
        document.getElementById('generateReport').addEventListener('click', () => this.generateReport());

        // Message testing
        document.getElementById('sendMessage').addEventListener('click', () => this.sendTestMessage());

        // Show/hide status dropdown based on message type
        document.getElementById('testMessageType').addEventListener('change', (e) => {
            const statusContainer = document.getElementById('testStatusContainer');
            if (e.target.value === 'update-status') {
                statusContainer.style.display = 'block';
            } else {
                statusContainer.style.display = 'none';
            }
        });

        // Draggable statistics window
        document.getElementById('toggleQueueStats').addEventListener('click', () => this.toggleStatsWindow());
        document.getElementById('closeStats').addEventListener('click', () => this.hideStatsWindow());
        document.getElementById('minimizeStats').addEventListener('click', () => this.minimizeStatsWindow());

        // Initialize draggable functionality
        this.initDraggable();
    }

    addOrderItem() {
        const container = document.getElementById('orderItems');
        const itemDiv = document.createElement('div');
        itemDiv.className = 'row mb-2 order-item';
        itemDiv.innerHTML = `
            <div class="col-md-5">
                <input type="text" class="form-control product-name" placeholder="Product name" value="Laptop Pro">
            </div>
            <div class="col-md-3">
                <input type="number" class="form-control quantity" placeholder="Qty" value="1" min="1">
            </div>
            <div class="col-md-3">
                <input type="number" class="form-control unit-price" placeholder="Price" value="1299.99" min="0" step="0.01">
            </div>
            <div class="col-md-1">
                <button type="button" class="btn btn-danger btn-sm remove-item">
                    <i class="fas fa-trash"></i>
                </button>
            </div>
        `;
        container.appendChild(itemDiv);
    }

    async createOrder() {
        try {
            const customerIdValue = document.getElementById('customerId').value;
            const customerNote = document.getElementById('customerNote').value;
            const orderItems = this.getOrderItems();

            if (orderItems.length === 0) {
                this.showAlert('Please add at least one order item', 'warning');
                return;
            }

            // Validate and convert customerId to proper GUID format
            let customerId;
            if (!customerIdValue || customerIdValue.trim() === '') {
                customerId = this.generateGuid();
            } else if (this.isValidGuid(customerIdValue)) {
                customerId = customerIdValue.trim();
            } else {
                // If it's a simple string or non-GUID format, generate a new GUID
                customerId = this.generateGuid();
            }

            const orderData = {
                customerId: customerId,
                customerNote: customerNote,
                items: orderItems
            };

            const response = await fetch(`${this.baseApiUrl}/orders`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(orderData)
            });

            if (response.ok) {
                const result = await response.json();
                this.showAlert(`Order created successfully! Order ID: ${result.orderId}`, 'success');
                this.resetForm();
                await this.loadOrders();
                await this.loadStatistics();
            } else {
                let error;
                try {
                    error = await response.json();
                } catch (e) {
                    error = { error: `HTTP ${response.status}: ${response.statusText}` };
                }
                this.showAlert(`Failed to create order: ${error.error || error.detail || 'Unknown error'}`, 'danger');
            }
        } catch (error) {
            console.error('Error creating order:', error);
            this.showAlert('Error creating order. Please try again.', 'danger');
        }
    }

    getOrderItems() {
        const items = [];
        document.querySelectorAll('.order-item').forEach(item => {
            const productName = item.querySelector('.product-name').value;
            const quantity = parseInt(item.querySelector('.quantity').value);
            const unitPrice = parseFloat(item.querySelector('.unit-price').value);

            if (productName && quantity > 0 && unitPrice >= 0) {
                items.push({ productName, quantity, unitPrice });
            }
        });
        return items;
    }

    resetForm() {
        document.getElementById('createOrderForm').reset();
        document.getElementById('orderItems').innerHTML = `
            <div class="row mb-2 order-item">
                <div class="col-md-5">
                    <input type="text" class="form-control product-name" placeholder="Product name" value="Laptop Pro">
                </div>
                <div class="col-md-3">
                    <input type="number" class="form-control quantity" placeholder="Qty" value="1" min="1">
                </div>
                <div class="col-md-3">
                    <input type="number" class="form-control unit-price" placeholder="Price" value="1299.99" min="0" step="0.01">
                </div>
                <div class="col-md-1">
                    <button type="button" class="btn btn-danger btn-sm remove-item">
                        <i class="fas fa-trash"></i>
                    </button>
                </div>
            </div>
        `;
    }

    async loadOrders() {
        try {
            const statusFilter = document.getElementById('statusFilter').value;
            let url = `${this.baseApiUrl}/orders`;
            if (statusFilter) {
                url = `${this.baseApiUrl}/orders?status=${statusFilter}`;
            }

            const response = await fetch(url);
            if (response.ok) {
                const data = await response.json();
                if (data.orders) {
                    this.currentOrders = data.orders;
                    this.renderOrders(data.orders);
                } else {
                    this.currentOrders = data;
                    this.renderOrders(data);
                }
            }
        } catch (error) {
            console.error('Error loading orders:', error);
            this.showAlert('Error loading orders', 'danger');
        }
    }

    renderOrders(orders) {
        const container = document.getElementById('ordersList');
        if (!orders || orders.length === 0) {
            container.innerHTML = `
                <div class="text-center py-4">
                    <i class="fas fa-inbox fa-3x text-muted mb-3"></i>
                    <p class="text-muted">No orders found</p>
                </div>
            `;
            return;
        }

        container.innerHTML = orders.map(order => `
            <div class="card mb-3 order-card" data-order-id="${order.orderId}">
                <div class="card-body">
                    <div class="row align-items-center">
                        <div class="col-md-8">
                            <h6 class="card-title mb-1">
                                <small class="text-muted">Order ID:</small><br>
                                <code class="order-id-display">${this.formatOrderId(order.orderId)}</code>
                            </h6>
                            <p class="card-text text-muted mb-1">
                                <small><i class="fas fa-user"></i> Customer: <span class="customer-id-display">${this.formatOrderId(order.customerId)}</span></small>
                            </p>
                            <p class="card-text mb-2">
                                <small><i class="fas fa-box"></i> ${order.itemCount || order.items?.length || 0} items</small>
                                <small class="ms-3"><i class="fas fa-dollar"></i> $${order.totalAmount?.toFixed(2) || '0.00'}</small>
                            </p>
                        </div>
                        <div class="col-md-4 text-end">
                            ${this.getStatusBadge(order.status)}
                            <br>
                            <div class="mt-2">
                                <button class="btn btn-sm btn-outline-primary me-1 order-id-copy-btn" onclick="app.copyOrderId('${order.orderId}')" title="复制订单ID">
                                    <i class="fas fa-copy"></i>
                                </button>
                                <button class="btn btn-sm btn-outline-primary" onclick="app.viewOrderDetails('${order.orderId}')">
                                    <i class="fas fa-eye"></i> 查看
                                </button>
                            </div>
                        </div>
                    </div>
                    ${order.customerNote ? `<p class="card-text text-muted"><small><strong>备注:</strong> ${order.customerNote}</small></p>` : ''}
                </div>
            </div>
        `).join('');
    }

    getStatusBadge(status) {
        // Handle both string and numeric status values
        const statusStr = typeof status === 'string' ? status : status.toString();
        const badges = {
            '0': '<span class="badge bg-warning">Pending</span>',
            '1': '<span class="badge bg-info">Processing</span>',
            '2': '<span class="badge bg-success">Completed</span>',
            '3': '<span class="badge bg-danger">Cancelled</span>',
            'Pending': '<span class="badge bg-warning">Pending</span>',
            'Processing': '<span class="badge bg-info">Processing</span>',
            'Completed': '<span class="badge bg-success">Completed</span>',
            'Cancelled': '<span class="badge bg-danger">Cancelled</span>'
        };
        return badges[statusStr] || badges['Unknown'] || '<span class="badge bg-secondary">Unknown</span>';
    }

    async loadStatistics() {
        try {
            const response = await fetch(`${this.baseApiUrl}/orders/stats`);
            if (response.ok) {
                const stats = await response.json();
                document.getElementById('totalOrders').textContent = stats.totalOrders || 0;
                document.getElementById('completedOrders').textContent = stats.completedOrders || 0;
                document.getElementById('pendingOrders').textContent = stats.pendingOrders || 0;
                document.getElementById('totalRevenue').textContent = `$${(stats.totalRevenue || 0).toFixed(2)}`;
            }
        } catch (error) {
            console.error('Error loading statistics:', error);
        }
    }

    async checkWolverineStatus() {
        try {
            // Call the new Wolverine status API
            const response = await fetch(`${this.baseApiUrl}/wolverine/queue/stats`);
            if (response.ok) {
                const data = await response.json();
                console.log('Wolverine Status Data:', data);

                // Update Wolverine info panel
                document.getElementById('wolverineInfo').innerHTML = `
                    <div class="text-center">
                        <i class="fas fa-bolt fa-2x text-success mb-2"></i>
                        <h6 class="text-success">Wolverine Active</h6>
                        <p class="small mb-0">Total Orders: ${data.totalOrders || 0}</p>
                        <p class="small mb-0">Active Workers: ${data.activeWorkers || '1'}</p>
                        <p class="small mb-0">Processing Rate: ${data.processingRate || '0'} msg/s</p>
                    </div>
                `;
                document.getElementById('wolverineStatus').className = 'wolverine-status wolverine-active';

                // Update queue metrics display
                this.updateQueueStatusDisplay({
                    currentQueueLength: data.currentQueueLength || 0,
                    processingRate: parseFloat(data.processingRate) || 0,
                    errorRate: parseFloat(data.errorRate) || 0,
                    avgResponseTime: parseInt(data.avgResponseTime) || 0,
                    activeWorkers: data.activeWorkers || '1',
                    failedMessages: data.failedMessages || '0',
                    successfulMessages: data.successfulMessages || '0'
                });
            } else {
                console.error('Wolverine API error:', response.status, response.statusText);
                document.getElementById('wolverineInfo').innerHTML = `
                    <div class="text-center">
                        <i class="fas fa-exclamation-triangle fa-2x text-warning mb-2"></i>
                        <h6 class="text-warning">Wolverine API Error</h6>
                        <p class="small text-warning mb-0">Status: ${response.status}</p>
                    </div>
                `;
                document.getElementById('wolverineStatus').className = 'wolverine-status bg-warning text-white';
            }
        } catch (error) {
            console.error('Error checking Wolverine status:', error);
            document.getElementById('wolverineInfo').innerHTML = `
                <div class="text-center">
                    <i class="fas fa-exclamation-triangle fa-2x text-danger mb-2"></i>
                    <h6 class="text-danger">Wolverine Error</h6>
                    <p class="small text-danger mb-0">${error.message}</p>
                </div>
            `;
            document.getElementById('wolverineStatus').className = 'wolverine-status bg-danger text-white';
        }
    }

    async loadEndpoints() {
        const endpoints = [
            { method: 'GET', path: '/api/orders', description: 'List all orders' },
            { method: 'GET', path: '/api/orders/{id}', description: 'Get order by ID' },
            { method: 'POST', path: '/api/orders', description: 'Create new order' },
            { method: 'POST', path: '/api/orders/{id}/process', description: 'Process order' },
            { method: 'POST', path: '/api/orders/{id}/cancel', description: 'Cancel order' },
            { method: 'GET', path: '/api/orders/stats', description: 'Order statistics' },
            { method: 'GET', path: '/api/seed', description: 'Seed database' },
            { method: 'POST', path: '/api/seed', description: 'Seed database with options' },
            { method: 'GET', path: '/api/seed/report', description: 'Seed data report' },
            { method: 'GET', path: '/api/seed/stats/by-status', description: 'Stats by status' },
            { method: 'GET', path: '/api/seed/stats/by-products', description: 'Stats by products' },
            { method: 'GET', path: '/api/seed/stats/timeline', description: 'Timeline stats' }
        ];

        const container = document.getElementById('endpointsList');
        container.innerHTML = endpoints.map(endpoint => `
            <div class="border-bottom pb-2 mb-2">
                <div class="d-flex align-items-center">
                    <span class="badge bg-${endpoint.method === 'GET' ? 'primary' : 'success'} me-2">
                        ${endpoint.method}
                    </span>
                    <code class="flex-grow-1">${endpoint.path}</code>
                </div>
                <small class="text-muted">${endpoint.description}</small>
            </div>
        `).join('');
    }

    async seedDatabase() {
        try {
            this.showLoading('Seeding database...');
            const response = await fetch(`${this.baseApiUrl}/seed`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({})
            });

            if (response.ok) {
                const result = await response.json();
                this.showAlert('Database seeded successfully!', 'success');
                await this.loadOrders();
                await this.loadStatistics();
            } else {
                const error = await response.json();
                this.showAlert(`Failed to seed database: ${error.detail || 'Unknown error'}`, 'danger');
            }
        } catch (error) {
            console.error('Error seeding database:', error);
            this.showAlert('Error seeding database', 'danger');
        } finally {
            this.hideLoading();
        }
    }

    async resetDatabase() {
        if (!confirm('Are you sure you want to reset the database? This will delete all existing data.')) {
            return;
        }

        try {
            this.showLoading('Resetting database...');
            const response = await fetch(`${this.baseApiUrl}/seed`, {
                method: 'DELETE'
            });

            if (response.ok) {
                const result = await response.json();
                this.showAlert('Database reset successfully!', 'success');
                await this.loadOrders();
                await this.loadStatistics();
            } else {
                const error = await response.json();
                this.showAlert(`Failed to reset database: ${error.detail || 'Unknown error'}`, 'danger');
            }
        } catch (error) {
            console.error('Error resetting database:', error);
            this.showAlert('Error resetting database', 'danger');
        } finally {
            this.hideLoading();
        }
    }

    async generateReport() {
        try {
            this.showLoading('Generating report...');
            const response = await fetch(`${this.baseApiUrl}/seed/report`);
            if (response.ok) {
                const report = await response.json();
                this.displayReport(report);
            } else {
                const error = await response.json();
                this.showAlert(`Failed to generate report: ${error.detail || 'Unknown error'}`, 'danger');
            }
        } catch (error) {
            console.error('Error generating report:', error);
            this.showAlert('Error generating report', 'danger');
        } finally {
            this.hideLoading();
        }
    }

    displayReport(report) {
        // Create a modal to display the report
        const modalHtml = `
            <div class="modal fade" id="reportModal" tabindex="-1">
                <div class="modal-dialog modal-lg">
                    <div class="modal-content">
                        <div class="modal-header">
                            <h5 class="modal-title">Database Seed Report</h5>
                            <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
                        </div>
                        <div class="modal-body">
                            <div class="alert alert-info">
                                <strong>${report.message || 'Seed Data Report'}</strong>
                            </div>
                            <div class="row">
                                <div class="col-md-6">
                                    <div class="card">
                                        <div class="card-header">
                                            <h6 class="mb-0">Database Information</h6>
                                        </div>
                                        <div class="card-body">
                                            <p><strong>Database:</strong> ${report.databaseName || 'N/A'}</p>
                                            <p><strong>Provider:</strong> ${report.databaseProvider || 'N/A'}</p>
                                            <p><strong>Last Seeded:</strong> ${report.lastSeeded ? new Date(report.lastSeeded).toLocaleString() : 'N/A'}</p>
                                        </div>
                                    </div>
                                </div>
                                <div class="col-md-6">
                                    <div class="card">
                                        <div class="card-header">
                                            <h6 class="mb-0">Seed Statistics</h6>
                                        </div>
                                        <div class="card-body">
                                            <p><strong>Total Orders:</strong> ${report.totalOrders || 0}</p>
                                            <p><strong>Total Items:</strong> ${report.totalItems || 0}</p>
                                            <p><strong>Customers:</strong> ${report.totalCustomers || 0}</p>
                                        </div>
                                    </div>
                                </div>
                            </div>
                            ${report.ordersByStatus ? `
                            <div class="row mt-3">
                                <div class="col-12">
                                    <div class="card">
                                        <div class="card-header">
                                            <h6 class="mb-0">Orders by Status</h6>
                                        </div>
                                        <div class="card-body">
                                            <div class="row">
                                                ${Object.entries(report.ordersByStatus).map(([status, count]) => `
                                                    <div class="col-md-3">
                                                        <div class="text-center">
                                                            <h4>${count}</h4>
                                                            <p class="text-muted">${status}</p>
                                                        </div>
                                                    </div>
                                                `).join('')}
                                            </div>
                                        </div>
                                    </div>
                                </div>
                            </div>
                            ` : ''}
                            ${report.topProducts ? `
                            <div class="row mt-3">
                                <div class="col-12">
                                    <div class="card">
                                        <div class="card-header">
                                            <h6 class="mb-0">Top Products</h6>
                                        </div>
                                        <div class="card-body">
                                            <div class="row">
                                                ${Object.entries(report.topProducts).slice(0, 5).map(([product, count]) => `
                                                    <div class="col-md-4">
                                                        <div class="text-center">
                                                            <h6>${product}</h6>
                                                            <p class="text-muted">${count} units</p>
                                                        </div>
                                                    </div>
                                                `).join('')}
                                            </div>
                                        </div>
                                    </div>
                                </div>
                            </div>
                            ` : ''}
                        </div>
                        <div class="modal-footer">
                            <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Close</button>
                            <button type="button" class="btn btn-primary" onclick="app.printReport()">Print Report</button>
                        </div>
                    </div>
                </div>
            </div>
        `;

        // Remove existing modal if any
        const existingModal = document.getElementById('reportModal');
        if (existingModal) {
            existingModal.remove();
        }

        // Add new modal to body
        document.body.insertAdjacentHTML('beforeend', modalHtml);

        // Show modal
        const modal = new bootstrap.Modal(document.getElementById('reportModal'));
        modal.show();

        // Clean up modal when hidden
        document.getElementById('reportModal').addEventListener('hidden.bs.modal', function() {
            this.remove();
        });
    }

    printReport() {
        const modalContent = document.querySelector('#reportModal .modal-body').innerHTML;
        const printWindow = window.open('', '_blank');
        printWindow.document.write(`
            <!DOCTYPE html>
            <html>
            <head>
                <title>Database Seed Report</title>
                <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.1.3/dist/css/bootstrap.min.css" rel="stylesheet">
            </head>
            <body>
                <div class="container mt-4">
                    <h2>Database Seed Report</h2>
                    <div>${modalContent}</div>
                </div>
                <script>
                    window.onload = function() {
                        window.print();
                        window.close();
                    }
                </script>
            </body>
            </html>
        `);
        printWindow.document.close();
    }

    async sendTestMessage() {
        try {
            const messageType = document.getElementById('testMessageType').value;
            const orderId = document.getElementById('testOrderId').value;

            let url, body, method;
            switch (messageType) {
                case 'create-order':
                    url = `${this.baseApiUrl}/orders`;
                    body = JSON.stringify({
                        customerId: this.generateGuid(),
                        customerNote: 'Test order from frontend',
                        items: [{ productName: 'Test Product', quantity: 1, unitPrice: 99.99 }]
                    });
                    method = 'POST';
                    break;
                case 'process-order':
                    if (!orderId) {
                        this.showAlert('Please enter an Order ID', 'warning');
                        return;
                    }
                    url = `${this.baseApiUrl}/orders/${orderId}/process`;
                    body = JSON.stringify({ processedBy: 'Frontend Test' });
                    method = 'POST';
                    break;
                case 'cancel-order':
                    if (!orderId) {
                        this.showAlert('Please enter an Order ID', 'warning');
                        return;
                    }
                    url = `${this.baseApiUrl}/orders/${orderId}/cancel`;
                    body = JSON.stringify({
                        reason: 'Test cancellation from frontend',
                        cancelledBy: 'Frontend Test'
                    });
                    method = 'POST';
                    break;
                case 'update-status':
                    if (!orderId) {
                        this.showAlert('Please enter an Order ID', 'warning');
                        return;
                    }
                    const statusSelect = document.getElementById('testStatus');
                    const statusValue = statusSelect ? parseInt(statusSelect.value) : 0;
                    url = `${this.baseApiUrl}/orders/${orderId}/status`;
                    body = JSON.stringify({ status: statusValue });
                    method = 'PUT';
                    break;
                case 'check-status':
                    if (!orderId) {
                        this.showAlert('Please enter an Order ID', 'warning');
                        return;
                    }
                    url = `${this.baseApiUrl}/orders/${orderId}/status`;
                    method = 'GET';
                    body = null;
                    break;
            }

            const response = await fetch(url, {
                method: method,
                headers: { 'Content-Type': 'application/json' },
                body: body
            });

            const resultDiv = document.getElementById('messageResult');
            if (response.ok) {
                const result = await response.json();
                resultDiv.innerHTML = `
                    <div class="alert alert-success">
                        <strong>Message sent successfully!</strong><br>
                        <pre>${JSON.stringify(result, null, 2)}</pre>
                    </div>
                `;
                await this.loadOrders();
                await this.loadStatistics();
            } else {
                const error = await response.json();
                resultDiv.innerHTML = `
                    <div class="alert alert-danger">
                        <strong>Failed to send message:</strong><br>
                        <pre>${JSON.stringify(error, null, 2)}</pre>
                    </div>
                `;
            }

            setTimeout(() => {
                resultDiv.innerHTML = '';
            }, 10000);

        } catch (error) {
            console.error('Error sending test message:', error);
            this.showAlert('Error sending test message', 'danger');
        }
    }

    generateGuid() {
        return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, function(c) {
            const r = Math.random() * 16 | 0;
            const v = c === 'x' ? r : (r & 0x3 | 0x8);
            return v.toString(16);
        });
    }

  isValidGuid(guidString) {
        if (!guidString || typeof guidString !== 'string') {
            return false;
        }

        // Basic GUID format validation (xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx)
        const guidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;
        return guidPattern.test(guidString.trim());
    }

  formatOrderId(orderId) {
        if (!orderId) return 'N/A';
        // If it's already a valid GUID format, show it nicely
        if (orderId.includes('-')) {
            return orderId;
        }
        // If it's a short version, return as-is
        return orderId;
    }

  copyOrderId(orderId) {
        if (!orderId) return;

        // Create a temporary textarea to copy to clipboard
        const textarea = document.createElement('textarea');
        textarea.value = orderId;
        document.body.appendChild(textarea);
        textarea.select();

        try {
            document.execCommand('copy');
            this.showAlert('Order ID copied to clipboard!', 'success');
        } catch (err) {
            console.error('Failed to copy Order ID:', err);
            this.showAlert('Failed to copy Order ID', 'danger');
        } finally {
            document.body.removeChild(textarea);
        }
    }

    viewOrderDetails(orderId) {
        if (!orderId) {
            this.showAlert('Order ID is required', 'warning');
            return;
        }

        // Find order in current orders
        const order = this.currentOrders.find(o => o.orderId === orderId);
        if (!order) {
            this.showAlert('Order not found', 'danger');
            return;
        }

        // Create a simple modal to show order details
        const modalHtml = `
            <div class="modal fade" id="orderDetailModal" tabindex="-1">
                <div class="modal-dialog modal-lg">
                    <div class="modal-content">
                        <div class="modal-header">
                            <h5 class="modal-title">Order Details</h5>
                            <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
                        </div>
                        <div class="modal-body">
                            <div class="row mb-3">
                                <div class="col-md-6">
                                    <strong>Order ID:</strong><br>
                                    <code class="order-id-display">${this.formatOrderId(order.orderId)}</code>
                                </div>
                                <div class="col-md-6">
                                    <strong>Status:</strong><br>
                                    ${this.getStatusBadge(order.status)}
                                </div>
                            </div>
                            <div class="row mb-3">
                                <div class="col-md-6">
                                    <strong>Customer ID:</strong><br>
                                    <code class="customer-id-display">${this.formatOrderId(order.customerId)}</code>
                                </div>
                                <div class="col-md-6">
                                    <strong>Total Amount:</strong><br>
                                    $${order.totalAmount?.toFixed(2) || '0.00'}
                                </div>
                            </div>
                            <div class="row mb-3">
                                <div class="col-md-12">
                                    <strong>Created:</strong> ${new Date(order.createdAt).toLocaleString()}
                                </div>
                            </div>
                            ${order.customerNote ? `
                            <div class="row mb-3">
                                <div class="col-md-12">
                                    <strong>Customer Note:</strong><br>
                                    ${order.customerNote}
                                </div>
                            </div>
                            ` : ''}
                            <div class="row mb-3">
                                <div class="col-md-12">
                                    <strong>Order Items:</strong>
                                    <div class="table-responsive mt-2">
                                        <table class="table table-sm">
                                            <thead>
                                                <tr>
                                                    <th>Product</th>
                                                    <th>Quantity</th>
                                                    <th>Unit Price</th>
                                                    <th>Total</th>
                                                </tr>
                                            </thead>
                                            <tbody>
                                                ${order.items?.map(item => `
                                                    <tr>
                                                        <td>${item.productName}</td>
                                                        <td>${item.quantity}</td>
                                                        <td>$${item.unitPrice?.toFixed(2) || '0.00'}</td>
                                                        <td>$${(item.quantity * (item.unitPrice || 0)).toFixed(2)}</td>
                                                    </tr>
                                                `).join('') || '<tr><td colspan="4">No items found</td></tr>'}
                                            </tbody>
                                        </table>
                                    </div>
                                </div>
                            </div>
                        </div>
                        <div class="modal-footer">
                            <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">Close</button>
                            <button type="button" class="btn btn-primary order-id-copy-btn" onclick="app.copyOrderId('${order.orderId}')">
                                <i class="fas fa-copy"></i> Copy Order ID
                            </button>
                        </div>
                    </div>
                </div>
            </div>
        `;

        // Remove existing modal if any
        const existingModal = document.getElementById('orderDetailModal');
        if (existingModal) {
            existingModal.remove();
        }

        // Add new modal to body
        document.body.insertAdjacentHTML('beforeend', modalHtml);

        // Show modal
        const modal = new bootstrap.Modal(document.getElementById('orderDetailModal'));
        modal.show();

        // Clean up modal when hidden
        document.getElementById('orderDetailModal').addEventListener('hidden.bs.modal', function() {
            this.remove();
        });
    }

    showAlert(message, type) {
        const alertHtml = `
            <div class="alert alert-${type} alert-dismissible fade show" role="alert">
                ${message}
                <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
            </div>
        `;

        const container = document.querySelector('.container-fluid');
        container.insertAdjacentHTML('afterbegin', alertHtml);

        setTimeout(() => {
            const alert = container.querySelector('.alert');
            if (alert) {
                alert.remove();
            }
        }, 5000);
    }

    showLoading(message) {
        const loadingHtml = `
            <div class="position-fixed top-50 start-50 translate-middle bg-white p-4 rounded shadow-lg" style="z-index: 9999;">
                <div class="text-center">
                    <div class="spinner-border" role="status">
                        <span class="visually-hidden">Loading...</span>
                    </div>
                    <p class="mt-2 mb-0">${message}</p>
                </div>
            </div>
        `;
        document.body.insertAdjacentHTML('beforeend', loadingHtml);
    }

    animateValue(element, newValue) {
        if (!element) return;

        const currentValue = parseFloat(element.textContent) || 0;
        const targetValue = parseFloat(newValue) || 0;

        // Simple number animation
        const duration = 1000; // 1 second
        const steps = 30;
        const increment = (targetValue - currentValue) / steps;
        let currentStep = 0;

        const timer = setInterval(() => {
            currentStep++;
            const value = currentValue + (increment * currentStep);
            element.textContent = value.toFixed(value % 1 === 0 ? 0 : 1);

            if (currentStep >= steps) {
                clearInterval(timer);
                element.textContent = targetValue.toFixed(targetValue % 1 === 0 ? 0 : 1);
            }
        }, duration / steps);
    }

    updateQueueStatusDisplay(metrics) {
        const statusElement = document.getElementById('queueStatus');
        if (!statusElement) return;

        let statusClass = 'message-processing';
        let statusText = 'Wolverine 正常运行';
        let statusIcon = 'fa-bolt';

        // Determine status based on error rate
        if (metrics.errorRate > 10) {
            statusClass = 'message-error';
            statusText = 'Wolverine 运行异常';
            statusIcon = 'fa-exclamation-triangle';
        } else if (metrics.errorRate > 5) {
            statusClass = 'message-processing';
            statusText = 'Wolverine 运行缓慢';
            statusIcon = 'fa-exclamation-triangle';
        } else if (metrics.errorRate > 0) {
            statusClass = 'message-processing';
            statusText = 'Wolverine 有少量错误';
            statusIcon = 'fa-exclamation-triangle';
        } else {
            statusClass = 'message-completed';
            statusText = 'Wolverine 运行良好';
            statusIcon = 'fa-check-circle';
        }

        statusElement.className = `message-status ${statusClass}`;
        statusElement.innerHTML = `
            <div class="text-center">
                <i class="fas ${statusIcon}"></i> ${statusText}
            </div>
        `;

        // Update queue metrics
        const elements = {
            'currentQueueLength': metrics.currentQueueLength || 0,
            'processingRate': metrics.processingRate || '0',
            'errorRate': metrics.errorRate || '0',
            'avgResponseTime': metrics.avgResponseTime || '0',
            'activeWorkers': metrics.activeWorkers || '1',
            'failedMessages': metrics.failedMessages || '0',
            'successfulMessages': metrics.successfulMessages || '0'
        };

        // Update each metric with animation
        Object.keys(elements).forEach(key => {
            const element = document.getElementById(key);
            if (element) {
                this.animateValue(element, elements[key]);
            }
        });
    }

    hideLoading() {
        const loading = document.querySelector('.position-fixed');
        if (loading) {
            loading.remove();
        }
    }

    setupAutoRefresh() {
        setInterval(() => {
            this.loadStatistics();
            this.checkWolverineStatus();
        }, 30000);
    }

    // Draggable statistics window functionality
    initDraggable() {
        const modal = document.getElementById('wolverineStatsModal');
        const header = document.getElementById('draggableHeader');
        let isDragging = false;
        let currentX;
        let currentY;
        let initialX;
        let initialY;
        let xOffset = 0;
        let yOffset = 0;

        header.addEventListener('mousedown', dragStart);
        document.addEventListener('mousemove', drag);
        document.addEventListener('mouseup', dragEnd);

        function dragStart(e) {
            initialX = e.clientX - xOffset;
            initialY = e.clientY - yOffset;

            if (e.target.closest('#draggableHeader')) {
                isDragging = true;
                modal.style.cursor = 'grabbing';
            }
        }

        function drag(e) {
            if (isDragging) {
                e.preventDefault();
                currentX = e.clientX - initialX;
                currentY = e.clientY - initialY;

                xOffset = currentX;
                yOffset = currentY;

                modal.style.transform = `translate(${currentX}px, ${currentY}px)`;
            }
        }

        function dragEnd(e) {
            initialX = currentX;
            initialY = currentY;
            isDragging = false;
            modal.style.cursor = 'auto';
        }
    }

    toggleStatsWindow() {
        const modal = document.getElementById('wolverineStatsModal');
        const button = document.getElementById('toggleQueueStats');
        const debugInfo = document.getElementById('debugInfo');

        console.log('toggleStatsWindow called');
        console.log('modal:', modal);
        console.log('button:', button);

        if (debugInfo) {
            debugInfo.textContent = '调试信息: 函数已调用';
        }

        if (modal.style.display === 'none' || modal.style.display === '') {
            // Reset any transform that might have been applied
            modal.style.transform = 'translate(0, 0)';
            modal.style.display = 'block';
            button.innerHTML = '<i class="fas fa-chart-line"></i> 隐藏队列统计窗口';
            if (debugInfo) {
                debugInfo.textContent = '调试信息: 窗口已显示';
            }
            // Start refreshing queue stats when window is shown
            this.startQueueStatsRefresh();
        } else {
            this.hideStatsWindow();
            if (debugInfo) {
                debugInfo.textContent = '调试信息: 窗口已隐藏';
            }
        }
    }

    hideStatsWindow() {
        const modal = document.getElementById('wolverineStatsModal');
        const button = document.getElementById('toggleQueueStats');

        modal.style.display = 'none';
        button.innerHTML = '<i class="fas fa-chart-line"></i> 显示队列统计窗口';
        // Stop refreshing queue stats when window is hidden
        this.stopQueueStatsRefresh();
    }

    minimizeStatsWindow() {
        const modal = document.getElementById('wolverineStatsModal');
        const content = modal.querySelector('.draggable-content');

        if (content.style.display === 'none') {
            content.style.display = 'block';
            modal.style.height = 'auto';
        } else {
            content.style.display = 'none';
            modal.style.height = '60px';
        }
    }

    startQueueStatsRefresh() {
        // Clear existing interval if any
        this.stopQueueStatsRefresh();

        // Refresh queue stats every 5 seconds when window is visible
        this.queueStatsInterval = setInterval(() => {
            this.checkWolverineStatus();
        }, 5000);
    }

    stopQueueStatsRefresh() {
        if (this.queueStatsInterval) {
            clearInterval(this.queueStatsInterval);
            this.queueStatsInterval = null;
        }
    }
}

// Initialize app when DOM is loaded
document.addEventListener('DOMContentLoaded', () => {
    window.app = new WolverineOrderApp();
});