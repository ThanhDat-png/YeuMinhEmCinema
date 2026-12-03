// Chỉ điều khiển phần giới thiệu. Không tự chuyển để người xem có đủ thời gian đọc.
// Khi tắt JavaScript, poster vẫn mở trang chi tiết bằng đường dẫn MVC thật.
/**
 * Khởi tạo phần phim giới thiệu nếu có vùng spotlight; gắn điều khiển chọn thủ công và giữ các liên kết MVC hiện có.
 * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
 */
(function () {
    'use strict';

    const spotlight = document.querySelector('[data-spotlight]');
    if (!spotlight) {
        return;
    }

    const slides = Array.from(spotlight.querySelectorAll('.spotlight-slide'));
    const choices = Array.from(spotlight.querySelectorAll('[data-spotlight-choice]'));
    const controls = spotlight.querySelector('.spotlight-controls');
    const counter = spotlight.querySelector('[data-spotlight-counter]');
    let current = 0;

    /**
     * Hiển thị phim giới thiệu theo vị trí vòng quanh danh sách, đồng bộ lựa chọn và bộ đếm.
     * @param {number} position Vị trí phim muốn hiện, có thể nằm ngoài khoảng để chuyển vòng.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    function show(position) {
        current = (position + slides.length) % slides.length;
        /**
         * Đồng bộ độ ẩn của từng phim sau khi đổi lựa chọn giới thiệu.
         * @param {HTMLElement} slide Phần tử phim đang duyệt.
         * @param {number} index Vị trí phần tử trong danh sách.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        slides.forEach(function (slide, index) {
            slide.hidden = index !== current;
        });
        /**
         * Đồng bộ lớp đang chọn và aria-pressed cho lựa chọn phim giới thiệu.
         * @param {HTMLElement} choice Phần tử lựa chọn phim.
         * @param {number} index Vị trí của lựa chọn.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        choices.forEach(function (choice, index) {
            choice.classList.toggle('is-active', index === current);
            choice.setAttribute('aria-pressed', String(index === current));
        });
        if (counter) {
            counter.textContent = (current + 1) + ' / ' + slides.length;
        }
    }

    /**
     * Thiết lập ngữ nghĩa nút và gắn sự kiện chọn phim cho từng lựa chọn giới thiệu.
     * @param {HTMLElement} choice Phần tử lựa chọn phim.
     * @param {number} index Vị trí phim tương ứng với lựa chọn.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    choices.forEach(function (choice, index) {
        choice.setAttribute('role', 'button');
        choice.setAttribute('aria-pressed', String(index === current));
        /**
         * Nhấp lựa chọn đổi phim giới thiệu bằng show; giữ thao tác mở liên kết khi có phím bổ trợ.
         * @param {MouseEvent} event Sự kiện chứa các cờ Ctrl, Meta, Shift và Alt.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        choice.addEventListener('click', function (event) {
            // Ctrl/Cmd/Shift + bấm giữ hành vi mở liên kết trong tab/cửa sổ mới.
            if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) {
                return;
            }
            event.preventDefault();
            show(index);
        });
        /**
         * Cho phép chọn phim giới thiệu bằng phím cách và ngăn cuộn trang mặc định.
         * @param {KeyboardEvent} event Sự kiện phím cần kiểm tra.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        choice.addEventListener('keydown', function (event) {
            if (event.key === ' ') {
                event.preventDefault();
                show(index);
            }
        });
    });

    if (slides.length > 1 && controls) {
        controls.hidden = false;
        /**
         * Nhấp lùi để hiện phim giới thiệu trước đó qua show.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        spotlight.querySelector('[data-spotlight-previous]').addEventListener('click', function () {
            show(current - 1);
        });
        /**
         * Nhấp tiến để hiện phim giới thiệu tiếp theo qua show.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        spotlight.querySelector('[data-spotlight-next]').addEventListener('click', function () {
            show(current + 1);
        });
    }
})();
