// Hiệu ứng giao diện chung: header dính khi cuộn, hiện dần khi cuộn tới, đếm số, ảnh ghép chuyển động.
(function () {
    'use strict';

    var reduceMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    // ---------- 1. Header: thêm bóng + thu gọn khi đã cuộn xuống ----------
    var header = document.getElementById('siteHeader');
    if (header) {
        // Header thu nhỏ làm trang dịch lên ~12px; nếu bật/tắt cùng một ngưỡng thì vị trí cuộn bị đẩy qua lại
        // quanh ngưỡng => header giật liên tục. Dùng 2 ngưỡng cách xa nhau (trễ) để không lặp.
        var scrolled = false;
        var onScroll = function () {
            var y = window.scrollY;
            if (!scrolled && y > 64) { scrolled = true; header.classList.add('is-scrolled'); }
            else if (scrolled && y < 8) { scrolled = false; header.classList.remove('is-scrolled'); }
        };
        onScroll();
        window.addEventListener('scroll', onScroll, { passive: true });
    }

    // ---------- 2. Menu thả xuống: rê chuột là mở trên máy tính (bấm vẫn hoạt động như cũ) ----------
    var hoverable = window.matchMedia('(hover: hover) and (min-width: 992px)');
    document.querySelectorAll('.nav-hover').forEach(function (item) {
        var toggle = item.querySelector('[data-bs-toggle="dropdown"]');
        if (!toggle || !window.bootstrap) return;
        var dd = bootstrap.Dropdown.getOrCreateInstance(toggle);
        var timer;
        item.addEventListener('mouseenter', function () { if (hoverable.matches) { clearTimeout(timer); dd.show(); } });
        item.addEventListener('mouseleave', function () { if (hoverable.matches) { timer = setTimeout(function () { dd.hide(); }, 120); } });
    });

    // ---------- 3. Hiện dần khi cuộn tới ----------
    // Tự gắn hiệu ứng cho các khối trên trang chủ; trang khác có thể dùng thuộc tính data-reveal="up|left|right|zoom".
    var autoTargets = [
        ['.home-section .eyebrow, .home-section .section-title, .home-section > .text-center > p', 'up'],
        ['.home-stat, .job-row, .major-card, .employer-card, .role-card, .step-card, .review-card, .accordion-item', 'up'],
        ['.promo-banner', 'zoom'],
        ['.check-list li', 'left'],
        ['.rating-summary, .home-cta', 'up'],
        ['.photo-collage .pc-main', 'right'],
        ['.photo-collage .pc-small', 'up'],
        ['.photo-collage .pc-badge', 'pop'],
        ['#gioi-thieu h3, #gioi-thieu p', 'left'],
        ['.about-art', 'zoom']
    ];
    if (document.querySelector('.hero-band')) {
        autoTargets.forEach(function (pair) {
            document.querySelectorAll(pair[0]).forEach(function (el) {
                if (!el.hasAttribute('data-reveal')) el.setAttribute('data-reveal', pair[1]);
            });
        });
    }

    var revealEls = Array.prototype.slice.call(document.querySelectorAll('[data-reveal]'));
    // Phần tử cùng cha xuất hiện lần lượt (so le 70ms) cho cảm giác "bay ra dần"
    revealEls.forEach(function (el) {
        var siblings = Array.prototype.filter.call(el.parentElement.children, function (c) { return c.hasAttribute('data-reveal'); });
        var idx = siblings.indexOf(el);
        if (idx < 0 && el.parentElement.parentElement) {
            // thẻ nằm trong cột (.col-*) thì so le theo thứ tự cột
            var cols = Array.prototype.slice.call(el.parentElement.parentElement.children);
            idx = cols.indexOf(el.parentElement);
        }
        el.style.setProperty('--reveal-delay', Math.min(Math.max(idx, 0), 8) * 70 + 'ms');
    });

    if (reduceMotion || !('IntersectionObserver' in window)) {
        revealEls.forEach(function (el) { el.classList.add('is-visible'); });
    } else {
        document.documentElement.classList.add('reveal-ready');
        var io = new IntersectionObserver(function (entries) {
            entries.forEach(function (e) {
                if (e.isIntersecting) {
                    var el = e.target;
                    el.classList.add('is-visible');
                    io.unobserve(el);
                    // Hiện xong thì bỏ hiệu ứng để hover của thẻ không bị chậm theo độ trễ so le
                    el.addEventListener('transitionend', function done(ev) {
                        if (ev.propertyName !== 'opacity') return;
                        el.removeEventListener('transitionend', done);
                        el.removeAttribute('data-reveal');
                        el.style.removeProperty('--reveal-delay');
                    });
                }
            });
        }, { rootMargin: '0px 0px -8% 0px', threshold: 0.12 });
        revealEls.forEach(function (el) { io.observe(el); });
    }

    // ---------- 4. Đếm số tăng dần khi số liệu xuất hiện ----------
    var counters = document.querySelectorAll('.home-stat-value, .pc-badge strong, .rating-big');
    var animateCount = function (el) {
        var raw = el.textContent.trim();
        var decimals = raw.indexOf(',') > -1 ? raw.split(',')[1].length : 0;
        var target = parseFloat(raw.replace(/\./g, '').replace(',', '.'));
        if (isNaN(target) || target === 0) return;
        var start = null, duration = 1100;
        var step = function (ts) {
            if (start === null) start = ts;
            var p = Math.min((ts - start) / duration, 1);
            var eased = 1 - Math.pow(1 - p, 3);
            el.textContent = (target * eased).toFixed(decimals).replace('.', ',');
            if (p < 1) requestAnimationFrame(step); else el.textContent = raw;
        };
        requestAnimationFrame(step);
    };
    if (!reduceMotion && 'IntersectionObserver' in window) {
        var co = new IntersectionObserver(function (entries) {
            entries.forEach(function (e) {
                if (e.isIntersecting) { animateCount(e.target); co.unobserve(e.target); }
            });
        }, { threshold: 0.6 });
        counters.forEach(function (el) { co.observe(el); });
    }

    // ---------- 5. Ảnh ghép: nghiêng nhẹ theo chuột ----------
    var collage = document.querySelector('.photo-collage');
    if (collage && !reduceMotion && hoverable.matches) {
        collage.addEventListener('mousemove', function (ev) {
            var r = collage.getBoundingClientRect();
            var x = (ev.clientX - r.left) / r.width - 0.5;
            var y = (ev.clientY - r.top) / r.height - 0.5;
            collage.style.setProperty('--tx', (x * 14).toFixed(1) + 'px');
            collage.style.setProperty('--ty', (y * 14).toFixed(1) + 'px');
        });
        collage.addEventListener('mouseleave', function () {
            collage.style.setProperty('--tx', '0px');
            collage.style.setProperty('--ty', '0px');
        });
    }
})();
