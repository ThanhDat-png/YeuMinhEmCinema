// Ảnh thiếu hoặc đường dẫn WinForms không truy cập được dùng ảnh thay thế trung tính.
// Khoảng neo theo chiều cao menu thực tế, kể cả tên khách dài và menu nhiều hàng.
const header = document.querySelector('.site-header');
if (header) {
    /**
     * Khi chiều cao header đổi, cập nhật khoảng neo CSS bằng chiều cao thực tế cộng 20 pixel.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    const resize = new ResizeObserver(function () {
        document.documentElement.style.setProperty(
            '--header-offset',
            (header.getBoundingClientRect().height + 20) + 'px');
    });
    resize.observe(header);
}

/**
 * Gắn ảnh dự phòng cho poster, backdrop và phát hiện cả lỗi ảnh xảy ra trước khi gắn listener.
 * @param {HTMLImageElement} image Ảnh trên trang đang được xét.
 * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
 */
document.querySelectorAll('img').forEach(function (image) {
    if (image.classList.contains('film-backdrop') || image.classList.contains('slide-poster') || image.closest('.poster-wrap')) {
        // complete/naturalWidth phát hiện lỗi xảy ra trước khi script gắn sự kiện.
        // Gỡ listener trước khi đổi src để ảnh thay thế lỗi không tạo vòng lặp.
        let replaced = false;
        /**
         * Thay poster lỗi bằng ảnh dự phòng đúng một lần, gỡ listener trước khi đổi src để tránh vòng lặp lỗi.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        function replacePoster() {
            if (replaced) {
                return;
            }
            replaced = true;
            image.removeEventListener('error', replacePoster);
            image.src = '/images/poster-placeholder.svg';
        }
        image.addEventListener('error', replacePoster);
        if (image.complete && image.naturalWidth === 0) {
            replacePoster();
        }
    }
});

// Form GET vẫn hoạt động khi tắt JavaScript. Khóa nút trong lúc chờ trang mới.
/**
 * Gắn trạng thái chờ cho từng form có data-loading trước khi chuyển trang.
 * @param {HTMLFormElement} form Form GET cần hiển thị đang tải.
 * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
 */
document.querySelectorAll('form[data-loading]').forEach(function (form) {
    /**
     * Khi gửi form tìm kiếm, khóa nút gửi, hiện chỉ báo tải và đặt aria-busy.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    form.addEventListener('submit', function () {
        form.querySelector('button[type="submit"]').disabled = true;
        form.querySelector('.loading').hidden = false;
        form.setAttribute('aria-busy', 'true');
    });
});
/**
 * Khi trang hiện lại, khôi phục các form data-loading để người dùng có thể gửi tiếp.
 * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
 */
window.addEventListener('pageshow', function () {
    /**
     * Mở nút gửi, ẩn chỉ báo và bỏ aria-busy trên một form đã trở lại.
     * @param {HTMLFormElement} form Form cần khôi phục trạng thái.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    document.querySelectorAll('form[data-loading]').forEach(function (form) {
        form.querySelector('button[type="submit"]').disabled = false;
        form.querySelector('.loading').hidden = true;
        form.removeAttribute('aria-busy');
    });
});

// Tự chuyển sau 5 giây; tạm nghỉ khi người dùng đọc hoặc thao tác.
const featured = document.querySelector('.featured');
if (featured) {
    const slides = Array.from(featured.querySelectorAll('.slide'));
    const dots = Array.from(featured.querySelectorAll('[data-slide]'));
    const pauseButton = featured.querySelector('[data-slide-pause]');
    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    let index = 0;
    let timer = null;
    let paused = reducedMotion.matches;
    let hovered = false;
    let touching = false;

    /**
     * Chuyển slide nổi bật theo chỉ số vòng và đồng bộ trạng thái các nút đánh dấu.
     * @param {number} next Chỉ số slide muốn chuyển đến, có thể vượt đầu hoặc cuối danh sách.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    function show(next) {
        index = (next + slides.length) % slides.length;
        /**
         * Hiện đúng slide nổi bật tương ứng với chỉ số đang chọn.
         * @param {HTMLElement} slide Phần tử slide đang duyệt.
         * @param {number} position Vị trí slide trong danh sách.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        slides.forEach(function (slide, position) {
            slide.hidden = position !== index;
        });
        /**
         * Cập nhật aria-pressed cho nút đánh dấu của slide đang chọn.
         * @param {HTMLElement} dot Nút đánh dấu slide.
         * @param {number} position Vị trí slide mà nút đại diện.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        dots.forEach(function (dot, position) {
            dot.setAttribute('aria-pressed', String(position === index));
        });
    }

    /**
     * Tạo lại timer chuyển slide mỗi 5 giây chỉ khi không tạm dừng, rê chuột, chạm, focus hoặc ẩn trang.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    function restart() {
        window.clearInterval(timer);
        timer = null;
        const hasFocus = featured.contains(document.activeElement);
        if (!paused && !hovered && !touching && !hasFocus && !document.hidden) {
            /**
             * Timer chuyển sang slide nổi bật tiếp theo qua show.
             * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
             */
            timer = window.setInterval(function () {
                show(index + 1);
            }, 5000);
        }
    }

    /**
     * Đồng bộ nhãn, aria-pressed của nút tạm dừng rồi xét chạy lại timer bằng restart.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    function updatePause() {
        if (pauseButton) {
            pauseButton.setAttribute('aria-pressed', String(paused));
            pauseButton.textContent = paused ? 'Tự chạy' : 'Tạm dừng';
        }
        restart();
    }

    if (slides.length > 1) {
        featured.querySelector('.slide-controls').hidden = false;
        /**
         * Nhấp lùi chuyển về slide trước và xét khởi động lại timer.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        document.getElementById('previous').addEventListener('click', function () {
            show(index - 1);
            restart();
        });
        /**
         * Nhấp tiến chuyển sang slide sau và xét khởi động lại timer.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        document.getElementById('next').addEventListener('click', function () {
            show(index + 1);
            restart();
        });
        /**
         * Gắn sự kiện chọn trực tiếp cho từng nút đánh dấu slide.
         * @param {HTMLElement} dot Nút có data-slide chứa chỉ số đích.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        dots.forEach(function (dot) {
            /**
             * Nhấp nút đánh dấu chuyển đến chỉ số trong data-slide rồi xét lại timer.
             * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
             */
            dot.addEventListener('click', function () {
                show(Number(dot.dataset.slide));
                restart();
            });
        });
        /**
         * Nhấp tạm dừng đảo cờ paused và đồng bộ trạng thái điều khiển.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        pauseButton?.addEventListener('click', function () {
            paused = !paused;
            updatePause();
        });
        /**
         * Rê chuột vào vùng nổi bật đánh dấu hovered để restart ngừng chuyển tự động.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        featured.addEventListener('mouseenter', function () {
            hovered = true;
            restart();
        });
        /**
         * Rời chuột khỏi vùng nổi bật xóa hovered để restart xét chuyển tự động tiếp.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        featured.addEventListener('mouseleave', function () {
            hovered = false;
            restart();
        });
        featured.addEventListener('focusin', restart);
        /**
         * Khi focus rời vùng nổi bật, chờ lượt xử lý kế tiếp rồi xét lại phần tử đang focus.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        featured.addEventListener('focusout', function () {
            window.setTimeout(restart, 0);
        });
        document.addEventListener('visibilitychange', restart);
        /**
         * Khi tùy chọn giảm chuyển động đổi, cập nhật cờ tạm dừng và nhãn điều khiển.
         * @param {MediaQueryListEvent} event Trạng thái matches mới của tùy chọn giảm chuyển động.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        reducedMotion.addEventListener('change', function (event) {
            paused = event.matches;
            updatePause();
        });
        let touchX = null;
        /**
         * Ghi tọa độ chạm ban đầu và tạm ngừng chuyển tự động trong lúc vuốt slide.
         * @param {TouchEvent} event Sự kiện chứa changedTouches để đọc clientX.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        featured.addEventListener('touchstart', function (event) {
            touchX = event.changedTouches[0].clientX;
            touching = true;
            restart();
        }, { passive: true });
        /**
         * Kết thúc vuốt: chuyển slide nếu lệch ngang hơn 45 pixel, xóa trạng thái chạm và xét lại timer.
         * @param {TouchEvent} event Sự kiện chứa vị trí chạm cuối để so với touchX.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        featured.addEventListener('touchend', function (event) {
            if (touchX !== null) {
                const difference = event.changedTouches[0].clientX - touchX;
                if (Math.abs(difference) > 45) {
                    show(index + (difference < 0 ? 1 : -1));
                }
            }
            touchX = null;
            touching = false;
            restart();
        }, { passive: true });
        /**
         * Hủy thao tác chạm xóa tọa độ, bỏ cờ touching và xét lại timer.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        featured.addEventListener('touchcancel', function () {
            touchX = null;
            touching = false;
            restart();
        }, { passive: true });
        updatePause();
    }
}

// Giữ giá trị nút vừa bấm trước khi khóa để form nhiều kết quả không mất thông tin.
/**
 * Gắn cơ chế chống gửi lặp cho mỗi form data-submit.
 * @param {HTMLFormElement} form Form cần khóa trong lúc gửi.
 * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
 */
document.querySelectorAll('form[data-submit]').forEach(function (form) {
    /**
     * Chặn gửi lặp, lưu name/value của nút gửi vào input ẩn trước khi khóa các nút và đặt aria-busy.
     * @param {SubmitEvent} event Sự kiện dùng đọc submitter và ngăn gửi trùng.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    form.addEventListener('submit', function (event) {
        if (form.dataset.busy === 'true') {
            event.preventDefault();
            return;
        }
        form.dataset.busy = 'true';
        const submitter = event.submitter;
        if (submitter && submitter.name) {
            const hidden = document.createElement('input');
            hidden.type = 'hidden';
            hidden.name = submitter.name;
            hidden.value = submitter.value;
            form.append(hidden);
        }
        /**
         * Khóa từng nút gửi sau khi đã giữ giá trị submitter trong form.
         * @param {HTMLButtonElement} button Nút gửi cần vô hiệu hóa.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        form.querySelectorAll('button[type="submit"]').forEach(function (button) {
            button.disabled = true;
        });
        form.setAttribute('aria-busy', 'true');
    });
});
/**
 * Khi trang hiện lại, khôi phục cờ chống gửi lặp và các nút của form data-submit.
 * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
 */
window.addEventListener('pageshow', function () {
    /**
     * Đưa một form trở lại trạng thái sẵn sàng gửi sau pageshow.
     * @param {HTMLFormElement} form Form cần bỏ trạng thái bận.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    document.querySelectorAll('form[data-submit]').forEach(function (form) {
        form.dataset.busy = 'false';
        form.removeAttribute('aria-busy');
        /**
         * Mở lại từng nút gửi khi form đã được khôi phục sau pageshow.
         * @param {HTMLButtonElement} button Nút gửi cần mở lại.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        form.querySelectorAll('button[type="submit"]').forEach(function (button) {
            button.disabled = false;
        });
    });
});

// Tổng này chỉ để xem trước; SQL luôn tính lại và giữ giá chính thức trong đơn.
const fnb = document.querySelector('[data-fnb]');
if (fnb) {
    const money = new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' });
    /**
     * Tính tổng xem trước từ tiền vé trong data-ticket-total và các món được nhập; cập nhật thành tiền từng món và tổng hiển thị.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    function updateEstimate() {
        let total = Number(fnb.dataset.ticketTotal);
        /**
         * Tính thành tiền món theo giá trong dataset nhân số lượng và cộng vào tổng dự kiến.
         * @param {HTMLInputElement} input Ô số lượng có data-price chứa đơn giá.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        fnb.querySelectorAll('input[data-price]').forEach(function (input) {
            const amount = Number(input.dataset.price) * Number(input.value);
            total += amount;
            input.closest('article').querySelector('[data-line-total]').textContent = money.format(amount);
        });
        document.getElementById('estimated-total').textContent = money.format(total);
    }
    // Giữ ô số lượng trong form để gửi đúng model, chỉ ẩn khi chưa chọn.
    /**
     * Đồng bộ dấu chọn, nút chọn và vùng số lượng của thẻ món theo giá trị ô nhập, không xóa ô khỏi form.
     * @param {HTMLElement} card Thẻ bắp nước chứa ô số lượng và nút chọn.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    function syncCard(card) {
        const input = card.querySelector('input[data-price]');
        const selected = Number(input.value) > 0;
        const button = card.querySelector('[data-fnb-select]');
        card.classList.toggle('is-selected', selected);
        button.setAttribute('aria-pressed', String(selected));
        button.textContent = selected ? 'Bỏ chọn' : 'Chọn món';
        card.querySelector('.fnb-quantity').hidden = !selected;
    }

    /**
     * Gắn chọn món, tăng giảm số lượng và cập nhật ước tính cho từng thẻ bắp nước.
     * @param {HTMLElement} card Thẻ món đang được thiết lập.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    fnb.querySelectorAll('.fnb-card').forEach(function (card) {
        const input = card.querySelector('input[data-price]');
        const select = card.querySelector('[data-fnb-select]');
        // Có thể bấm khoảng trống trên thẻ hoặc dùng nút chọn bằng bàn phím.
        /**
         * Đảo số lượng của món giữa 0 và 1 rồi đồng bộ thẻ cùng tổng tiền dự kiến.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        function toggle() {
            input.value = Number(input.value) > 0 ? '0' : '1';
            syncCard(card);
            updateEstimate();
        }
        select.addEventListener('click', toggle);
        /**
         * Nhấp khoảng trống thẻ sẽ chọn hoặc bỏ món, bỏ qua vùng nút, ô nhập, nhãn và điều khiển số lượng.
         * @param {MouseEvent} event Sự kiện dùng xác định phần tử được nhấp.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        card.addEventListener('click', function (event) {
            if (!event.target.closest('button, input, label, .fnb-quantity')) {
                toggle();
            }
        });
        /**
         * Gắn thao tác bước tăng hoặc giảm theo data-quantity-step của từng nút.
         * @param {HTMLButtonElement} button Nút chứa bước thay đổi số lượng.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        card.querySelectorAll('[data-quantity-step]').forEach(function (button) {
            /**
             * Nhấp tăng giảm cập nhật số lượng trong khoảng 0–99, đồng bộ thẻ và tổng dự kiến.
             * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
             */
            button.addEventListener('click', function () {
                const quantity = Number(input.value) || 0;
                input.value = String(Math.max(0, Math.min(99, quantity + Number(button.dataset.quantityStep))));
                syncCard(card);
                updateEstimate();
            });
        });
        /**
         * Khi đang gõ số lượng, chỉ cập nhật tổng để người dùng có thể xóa ô rồi nhập lại mà vùng nhập vẫn hiện.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        input.addEventListener('input', function () {
            // Cho phép xóa ô rồi gõ số mới mà không làm ô nhập biến mất.
            updateEstimate();
        });
        /**
         * Khi xác nhận thay đổi, đưa số lượng về số nguyên 0–99 rồi đồng bộ thẻ và tổng dự kiến.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        input.addEventListener('change', function () {
            input.value = String(Math.max(0, Math.min(99, Math.trunc(Number(input.value) || 0))));
            syncCard(card);
            updateEstimate();
        });
        syncCard(card);
    });
    fnb.addEventListener('input', updateEstimate);
    updateEstimate();
}

/**
 * Gắn thao tác in trình duyệt cho từng nút data-print trên trang đơn.
 * @param {HTMLButtonElement} button Nút được dùng mở hộp thoại in.
 * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
 */
document.querySelectorAll('[data-print]').forEach(function (button) {
    /**
     * Nhấp nút in gọi window.print để người dùng in hoặc lưu theo chức năng trình duyệt.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    button.addEventListener('click', function () {
        window.print();
    });
});

// Đồng hồ chỉ hiển thị; không tự đổi trạng thái đơn hoặc phát hành vé ở trình duyệt.
const deadline = document.querySelector('[data-deadline]');
if (deadline) {
    /**
     * Tính thời gian còn lại từ hạn trong dataset, cập nhật đồng hồ; khi tới hạn chỉ nhắc tải lại để server kiểm tra đơn.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    function updateDeadline() {
        const seconds = Math.max(0, Math.floor((Date.parse(deadline.dataset.deadline) - Date.now()) / 1000));
        if (seconds === 0) {
            deadline.textContent = 'Đã tới hạn giữ ghế. Tải lại để kiểm tra trạng thái từ server.';
        }
        else {
            deadline.textContent = 'Thời gian còn lại: ' + Math.floor(seconds / 60) + ' phút ' + seconds % 60 + ' giây';
        }
    }
    updateDeadline();
    setInterval(updateDeadline, 1000);
}
