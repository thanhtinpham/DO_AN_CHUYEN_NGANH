// VLXD Store - Enhanced UI/UX JavaScript
// Modern interactions and animations

document.addEventListener('DOMContentLoaded', function() {
    
    // ========================================
    // Session Management (5 phút timeout)
    // ========================================
    
    // Kiểm tra và theo dõi phiên đăng nhập
    function initSessionMonitoring() {
        // Chỉ chạy nếu người dùng đã đăng nhập
        if (document.querySelector('[data-user-logged-in]') || 
            document.body.classList.contains('logged-in')) {
            
            let sessionWarningShown = false;
            
            // Kiểm tra session mỗi 30 giây
            const sessionCheckInterval = setInterval(function() {
                fetch('/Auth/CheckSession')
                    .then(response => response.json())
                    .then(data => {
                        if (!data.isLoggedIn) {
                            // Session hết hạn
                            clearInterval(sessionCheckInterval);
                            showSessionExpiredModal();
                        } else if (data.timeRemaining <= 1 && !sessionWarningShown) {
                            // Cảnh báo khi còn 1 phút
                            sessionWarningShown = true;
                            showSessionWarning(data.timeRemaining);
                        }
                    })
                    .catch(error => {
                        console.log('Session check error:', error);
                    });
            }, 30000); // Kiểm tra mỗi 30 giây
            
            // Hiển thị thời gian còn lại trên header (nếu có)
            updateSessionTimer();
        }
    }
    
    // Hiển thị cảnh báo session sắp hết hạn
    function showSessionWarning(timeRemaining) {
        const warningHtml = `
            <div class="alert alert-warning alert-dismissible fade show position-fixed" 
                 style="top: 20px; right: 20px; z-index: 9999; min-width: 300px;" 
                 id="sessionWarning">
                <i class="fas fa-clock me-2"></i>
                <strong>Cảnh báo:</strong> Phiên đăng nhập sẽ hết hạn sau ${Math.ceil(timeRemaining)} phút.
                <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
            </div>
        `;
        
        document.body.insertAdjacentHTML('beforeend', warningHtml);
        
        // Tự động ẩn sau 10 giây
        setTimeout(() => {
            const warning = document.getElementById('sessionWarning');
            if (warning) {
                warning.remove();
            }
        }, 10000);
    }
    
    // Hiển thị modal khi session hết hạn
    function showSessionExpiredModal() {
        const modalHtml = `
            <div class="modal fade" id="sessionExpiredModal" tabindex="-1" data-bs-backdrop="static">
                <div class="modal-dialog modal-dialog-centered">
                    <div class="modal-content">
                        <div class="modal-header bg-warning text-dark">
                            <h5 class="modal-title">
                                <i class="fas fa-exclamation-triangle me-2"></i>
                                Phiên đăng nhập hết hạn
                            </h5>
                        </div>
                        <div class="modal-body text-center">
                            <i class="fas fa-clock fa-3x text-warning mb-3"></i>
                            <p class="mb-3">Phiên đăng nhập của bạn đã hết hạn sau 5 phút không hoạt động.</p>
                            <p class="text-muted">Vui lòng đăng nhập lại để tiếp tục sử dụng.</p>
                        </div>
                        <div class="modal-footer justify-content-center">
                            <a href="/Auth/Login" class="btn btn-primary">
                                <i class="fas fa-sign-in-alt me-2"></i>
                                Đăng nhập lại
                            </a>
                        </div>
                    </div>
                </div>
            </div>
        `;
        
        document.body.insertAdjacentHTML('beforeend', modalHtml);
        const modal = new bootstrap.Modal(document.getElementById('sessionExpiredModal'));
        modal.show();
    }
    
    // Cập nhật timer hiển thị thời gian còn lại
    function updateSessionTimer() {
        const timerElement = document.getElementById('sessionTimer');
        if (!timerElement) return;
        
        const updateTimer = setInterval(function() {
            fetch('/Auth/CheckSession')
                .then(response => response.json())
                .then(data => {
                    if (!data.isLoggedIn) {
                        clearInterval(updateTimer);
                        timerElement.innerHTML = '<i class="fas fa-times-circle text-danger"></i> Hết hạn';
                    } else {
                        const minutes = Math.ceil(data.timeRemaining);
                        const color = minutes <= 1 ? 'text-danger' : minutes <= 2 ? 'text-warning' : 'text-success';
                        timerElement.innerHTML = `<i class="fas fa-clock ${color}"></i> ${minutes}p`;
                    }
                })
                .catch(error => {
                    console.log('Timer update error:', error);
                });
        }, 60000); // Cập nhật mỗi phút
    }
    
    // Khởi tạo session monitoring
    initSessionMonitoring();
    
    // ========================================
    // Navigation Enhancements
    // ========================================
    
    // Enhanced sticky navbar with scroll effect
    const navbar = document.querySelector('.navbar');
    const header = document.querySelector('.main-header');
    
    if (navbar && header) {
        let lastScrollY = window.scrollY;
        
        window.addEventListener('scroll', function() {
            const currentScrollY = window.scrollY;
            
            // Add scrolled class for styling
            if (currentScrollY > 50) {
                navbar.classList.add('scrolled');
            } else {
                navbar.classList.remove('scrolled');
            }
            
            // Hide/show header on scroll (optional - uncomment if needed)
            // if (currentScrollY > lastScrollY && currentScrollY > 100) {
            //     header.style.transform = 'translateY(-100%)';
            // } else {
            //     header.style.transform = 'translateY(0)';
            // }
            
            lastScrollY = currentScrollY;
        });
        
        // Ensure header is always visible on page load
        header.style.transform = 'translateY(0)';
    }
    
    // Smooth scrolling for anchor links
    document.querySelectorAll('a[href^="#"]').forEach(anchor => {
        anchor.addEventListener('click', function (e) {
            e.preventDefault();
            const target = document.querySelector(this.getAttribute('href'));
            if (target) {
                target.scrollIntoView({
                    behavior: 'smooth',
                    block: 'start'
                });
            }
        });
    });
    
    // ========================================
    // Product Interactions
    // ========================================
    
    // Product filter functionality
    const filterButtons = document.querySelectorAll('.filter-buttons .btn');
    filterButtons.forEach(button => {
        button.addEventListener('click', function() {
            // Remove active class from all buttons
            filterButtons.forEach(btn => btn.classList.remove('active'));
            // Add active class to clicked button
            this.classList.add('active');
            
            // Filter products (placeholder - would connect to actual filtering logic)
            const filter = this.getAttribute('data-filter');
            console.log('Filtering by:', filter);
            
            // Add loading animation
            const productGrid = document.querySelector('.products-grid');
            if (productGrid) {
                productGrid.classList.add('loading');
                setTimeout(() => {
                    productGrid.classList.remove('loading');
                }, 500);
            }
        });
    });
    
    // Product card hover effects
    const productCards = document.querySelectorAll('.product-card');
    productCards.forEach(card => {
        card.addEventListener('mouseenter', function() {
            this.style.transform = 'translateY(-8px)';
        });
        
        card.addEventListener('mouseleave', function() {
            this.style.transform = 'translateY(0)';
        });
    });
    
    // Add to cart animation
    const addToCartButtons = document.querySelectorAll('.product-card .btn');
    addToCartButtons.forEach(button => {
        button.addEventListener('click', function(e) {
            e.preventDefault();
            
            // Add loading state
            const originalText = this.innerHTML;
            this.innerHTML = '<i class="fas fa-spinner fa-spin me-1"></i>Đang thêm...';
            this.disabled = true;
            
            // Simulate API call
            setTimeout(() => {
                this.innerHTML = '<i class="fas fa-check me-1"></i>Đã thêm';
                this.classList.remove('btn-primary');
                this.classList.add('btn-success');
                
                // Reset after 2 seconds
                setTimeout(() => {
                    this.innerHTML = originalText;
                    this.classList.remove('btn-success');
                    this.classList.add('btn-primary');
                    this.disabled = false;
                }, 2000);
            }, 1000);
        });
    });
    
    // ========================================
    // Form Enhancements
    // ========================================
    
    // Enhanced form validation
    const forms = document.querySelectorAll('form');
    forms.forEach(form => {
        form.addEventListener('submit', function(e) {
            const submitButton = this.querySelector('button[type="submit"]');
            if (submitButton) {
                submitButton.classList.add('loading');
                submitButton.disabled = true;
                
                // Re-enable after 3 seconds (in case of errors)
                setTimeout(() => {
                    submitButton.classList.remove('loading');
                    submitButton.disabled = false;
                }, 3000);
            }
        });
    });
    
    // Real-time form validation
    const inputs = document.querySelectorAll('.form-control');
    inputs.forEach(input => {
        input.addEventListener('blur', function() {
            validateField(this);
        });
        
        input.addEventListener('input', function() {
            // Clear validation state on input
            this.classList.remove('is-valid', 'is-invalid');
        });
    });
    
    function validateField(field) {
        const value = field.value.trim();
        const type = field.type;
        let isValid = true;
        
        // Basic validation
        if (field.hasAttribute('required') && !value) {
            isValid = false;
        }
        
        // Email validation
        if (type === 'email' && value) {
            const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
            isValid = emailRegex.test(value);
        }
        
        // Password validation
        if (field.name === 'Password' && value) {
            isValid = value.length >= 6;
        }
        
        // Apply validation classes
        if (value) {
            field.classList.toggle('is-valid', isValid);
            field.classList.toggle('is-invalid', !isValid);
        }
    }
    
    // ========================================
    // Scroll Animations
    // ========================================
    
    // Intersection Observer for scroll animations
    const observerOptions = {
        threshold: 0.1,
        rootMargin: '0px 0px -50px 0px'
    };
    
    const observer = new IntersectionObserver(function(entries) {
        entries.forEach(entry => {
            if (entry.isIntersecting) {
                entry.target.classList.add('visible');
            }
        });
    }, observerOptions);
    
    // Observe elements for scroll animations
    const animatedElements = document.querySelectorAll('.category-card, .testimonial-card, .feature-card, .product-card');
    animatedElements.forEach(el => {
        el.classList.add('scroll-fade');
        observer.observe(el);
    });
    
    // ========================================
    // Search Enhancements
    // ========================================
    
    const searchInput = document.querySelector('input[type="search"]');
    if (searchInput) {
        let searchTimeout;
        
        searchInput.addEventListener('input', function() {
            clearTimeout(searchTimeout);
            const query = this.value.trim();
            
            if (query.length >= 2) {
                searchTimeout = setTimeout(() => {
                    // Simulate search suggestions (would connect to actual search API)
                    console.log('Searching for:', query);
                }, 300);
            }
        });
    }
    
    // ========================================
    // Mobile Menu Enhancements
    // ========================================
    
    const navbarToggler = document.querySelector('.navbar-toggler');
    const navbarCollapse = document.querySelector('.navbar-collapse');
    
    if (navbarToggler && navbarCollapse) {
        navbarToggler.addEventListener('click', function() {
            // Add animation class
            navbarCollapse.classList.add('animating');
            
            setTimeout(() => {
                navbarCollapse.classList.remove('animating');
            }, 300);
        });
    }
    
    // ========================================
    // Utility Functions
    // ========================================
    
    // Show toast notification
    function showToast(message, type = 'success') {
        const toast = document.createElement('div');
        toast.className = `toast align-items-center text-white bg-${type} border-0`;
        toast.setAttribute('role', 'alert');
        toast.innerHTML = `
            <div class="d-flex">
                <div class="toast-body">${message}</div>
                <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>
            </div>
        `;
        
        // Add to page
        let toastContainer = document.querySelector('.toast-container');
        if (!toastContainer) {
            toastContainer = document.createElement('div');
            toastContainer.className = 'toast-container position-fixed top-0 end-0 p-3';
            document.body.appendChild(toastContainer);
        }
        
        toastContainer.appendChild(toast);
        
        // Initialize and show toast
        const bsToast = new bootstrap.Toast(toast);
        bsToast.show();
        
        // Remove from DOM after hiding
        toast.addEventListener('hidden.bs.toast', () => {
            toast.remove();
        });
    }
    
    // Debounce function
    function debounce(func, wait) {
        let timeout;
        return function executedFunction(...args) {
            const later = () => {
                clearTimeout(timeout);
                func(...args);
            };
            clearTimeout(timeout);
            timeout = setTimeout(later, wait);
        };
    }
    
    // ========================================
    // Performance Optimizations
    // ========================================
    
    // Lazy load images
    const images = document.querySelectorAll('img[data-src]');
    const imageObserver = new IntersectionObserver((entries, observer) => {
        entries.forEach(entry => {
            if (entry.isIntersecting) {
                const img = entry.target;
                img.src = img.dataset.src;
                img.classList.remove('lazy');
                imageObserver.unobserve(img);
            }
        });
    });
    
    images.forEach(img => imageObserver.observe(img));
    
    // Preload critical resources
    function preloadResource(href, as) {
        const link = document.createElement('link');
        link.rel = 'preload';
        link.href = href;
        link.as = as;
        document.head.appendChild(link);
    }
    
    // Console welcome message
    console.log('%c🏗️ VLXD Store - Vật liệu xây dựng chất lượng cao', 'color: #ff6f00; font-size: 16px; font-weight: bold;');
    console.log('%cWebsite được phát triển với ❤️ bởi đội ngũ VLXD Store', 'color: #666; font-size: 12px;');
    console.log('%c⏰ Phiên đăng nhập sẽ hết hạn sau 5 phút không hoạt động', 'color: #ff9800; font-size: 12px;');
});

// ========================================
// Global Utility Functions
// ========================================

// Format currency
function formatCurrency(amount) {
    return new Intl.NumberFormat('vi-VN', {
        style: 'currency',
        currency: 'VND'
    }).format(amount);
}

// Format number
function formatNumber(number) {
    return new Intl.NumberFormat('vi-VN').format(number);
}

// Get viewport size
function getViewportSize() {
    return {
        width: Math.max(document.documentElement.clientWidth || 0, window.innerWidth || 0),
        height: Math.max(document.documentElement.clientHeight || 0, window.innerHeight || 0)
    };
}

// Check if element is in viewport
function isInViewport(element) {
    const rect = element.getBoundingClientRect();
    return (
        rect.top >= 0 &&
        rect.left >= 0 &&
        rect.bottom <= (window.innerHeight || document.documentElement.clientHeight) &&
        rect.right <= (window.innerWidth || document.documentElement.clientWidth)
    );
}
