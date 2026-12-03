/* Nền trang trí độc lập: không truy cập dữ liệu, biểu mẫu hay nghiệp vụ đặt vé. */
/**
 * Khởi tạo canvas nền trời, điều khiển chuyển động và các sự kiện vòng đời trang khi canvas, nút và ngữ cảnh vẽ có sẵn.
 * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
 */
(() => {
    "use strict";

    const canvas = document.getElementById("cosmic-sky-canvas");
    const toggle = document.querySelector(".cosmic-motion-toggle");

    if (!canvas || !toggle) {
        return;
    }

    const context = canvas.getContext("2d");

    if (!context) {
        return;
    }

    // Đổi giá trị tại đây để điều chỉnh chuyển động (đơn vị: pixel / giây).
    const settings = {
        meteorSpeed: 30,
        desktopMeteorCount: 5,
        mobileMeteorCount: 3
    };

    const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)");
    let paused = reducedMotion.matches;
    let width = 0;
    let height = 0;
    let stars = [];
    let edges = [];
    let meteors = [];
    let animationFrame = 0;
    let lastFrameTime = 0;
    let elapsed = 0;
    let resizeTimer = 0;
    let pageActive = true;

    /**
     * Sinh số ngẫu nhiên dùng bố trí sao, sao băng và độ trễ trong cảnh trang trí.
     * @param {number} min Cận dưới của khoảng.
     * @param {number} max Cận trên của khoảng.
     * @returns {number} Số có giá trị từ min đến trước max khi min nhỏ hơn max.
     */
    const random = (min, max) => min + Math.random() * (max - min);

    /**
     * Tạo trạng thái sao băng; lần đầu rải trong màn hình, các lần sau tạo vị trí xuất phát phía trên.
     * @param {number} index Thứ tự sao băng để giãn thời gian bắt đầu khi khởi tạo.
     * @param {boolean} [initial=false] Có phải lần khởi tạo cảnh đầu hay không.
     * @returns {Object} Trạng thái gồm x, y, length, speedFactor và delay.
     */
    function createMeteor(index, initial = false) {
        return {
            x: initial ? random(0, width) : random(-width * .3, width * .7),
            y: initial ? random(0, height) : random(-height * .4, -50),
            length: random(85, 150),
            speedFactor: random(.7, 1),
            delay: initial ? index * 1.4 : random(0, 4)
        };
    }

    /**
     * Tạo sao theo diện tích màn hình, tính tối đa hai cạnh gần cho mỗi sao và chọn số sao băng theo chiều rộng.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    function createScene() {
        const count = Math.round(Math.min(175, Math.max(55, width * height / 7500)));

        /**
         * Tạo một sao với vị trí, bán kính và pha nhấp nháy ngẫu nhiên trong canvas.
         * @returns {Object} Dữ liệu sao gồm x, y, radius và phase.
         */
        stars = Array.from({ length: count }, () => ({
            x: random(0, width),
            y: random(0, height),
            radius: random(.5, 1.4),
            phase: random(0, Math.PI * 2)
        }));

        // Chỉ tính các cạnh khi thay đổi kích thước, không tính lại mỗi khung hình.
        edges = [];

        for (let i = 0; i < stars.length; i++) {
            const neighbours = [];

            for (let j = i + 1; j < stars.length; j++) {
                const distance = Math.hypot(
                    stars[i].x - stars[j].x,
                    stars[i].y - stars[j].y
                );

                if (distance < 120) {
                    neighbours.push({ index: j, distance });
                }
            }

            /**
             * Sắp các sao lân cận theo khoảng cách để chọn cạnh gần nhất khi dựng cảnh.
             * @param {Object} a Sao lân cận thứ nhất có distance.
             * @param {Object} b Sao lân cận thứ hai có distance.
             * @returns {number} Hiệu khoảng cách để sắp tăng dần.
             */
            neighbours.sort((a, b) => a.distance - b.distance);
            /**
             * Lưu cạnh nối với sao lân cận đã chọn và độ mạnh theo khoảng cách.
             * @param {Object} neighbour Sao lân cận gồm index và distance.
             * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
             */
            neighbours.slice(0, 2).forEach(neighbour => {
                edges.push([i, neighbour.index, 1 - neighbour.distance / 120]);
            });
        }

        const meteorCount = width < 700
            ? settings.mobileMeteorCount
            : settings.desktopMeteorCount;

        /**
         * Tạo từng sao băng ban đầu với độ trễ phụ thuộc thứ tự.
         * @param {undefined} _ Giá trị phần tử chưa khởi tạo, không sử dụng.
         * @param {number} index Thứ tự sao băng.
         * @returns {Object} Trạng thái sao băng từ createMeteor.
         */
        meteors = Array.from({ length: meteorCount }, (_, index) => createMeteor(index, true));
    }

    /**
     * Đồng bộ kích thước canvas theo cửa sổ và DPR tối đa 2, dựng lại cảnh rồi vẽ khung đứng ban đầu.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    function resize() {
        width = window.innerWidth;
        height = window.innerHeight;

        // Giới hạn DPR để giảm bộ nhớ canvas trên màn hình có mật độ điểm ảnh cao.
        const ratio = Math.min(window.devicePixelRatio || 1, 2);
        canvas.width = Math.round(width * ratio);
        canvas.height = Math.round(height * ratio);
        context.setTransform(ratio, 0, 0, ratio, 0, 0);

        createScene();
        draw(0);
    }

    /**
     * Xóa và vẽ lại cảnh trời; cập nhật sao nhấp nháy, di chuyển sao băng và tạo lại sao đã ra ngoài màn hình.
     * @param {number} delta Khoảng thời gian tăng thêm tính bằng giây.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    function draw(delta) {
        context.clearRect(0, 0, width, height);
        elapsed += delta;

        /**
         * Vẽ một cạnh nối sao với độ mờ tính từ độ mạnh được lưu khi tạo cảnh.
         * @param {Array} edge Bộ ba được tách thành from, to và strength trong tham số.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        edges.forEach(([from, to, strength]) => {
            context.strokeStyle = `rgba(63, 171, 255, ${.04 + .18 * strength})`;
            context.lineWidth = .65;
            context.beginPath();
            context.moveTo(stars[from].x, stars[from].y);
            context.lineTo(stars[to].x, stars[to].y);
            context.stroke();
        });

        /**
         * Vẽ một ngôi sao với độ sáng theo pha và thời gian tích lũy của cảnh.
         * @param {Object} star Trạng thái sao gồm vị trí, bán kính và pha.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        stars.forEach(star => {
            const opacity = .65 + Math.sin(elapsed * .4 + star.phase) * .2;
            context.fillStyle = `rgba(123, 222, 255, ${opacity})`;
            context.shadowColor = "#42cfff";
            context.shadowBlur = star.radius > 1.2 ? 9 : 0;
            context.beginPath();
            context.arc(star.x, star.y, star.radius, 0, Math.PI * 2);
            context.fill();
        });

        context.shadowBlur = 0;

        /**
         * Cập nhật độ trễ, vị trí và vẽ đầu, đuôi sao băng; thay sao mới khi đã vượt biên.
         * @param {Object} meteor Trạng thái sao băng đang cập nhật.
         * @param {number} index Vị trí để thay phần tử trong mảng meteors.
         * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
         */
        meteors.forEach((meteor, index) => {
            if (meteor.delay > 0) {
                meteor.delay -= delta;
                return;
            }

            // x và y cùng tăng: đầu sao luôn đi từ trên trái xuống dưới phải.
            meteor.x += delta * settings.meteorSpeed * meteor.speedFactor * .77;
            meteor.y += delta * settings.meteorSpeed * meteor.speedFactor * .64;

            if (meteor.x > width + meteor.length || meteor.y > height + meteor.length) {
                meteors[index] = createMeteor(index);
                return;
            }

            const tailX = meteor.x - meteor.length * .77;
            const tailY = meteor.y - meteor.length * .64;
            const trail = context.createLinearGradient(tailX, tailY, meteor.x, meteor.y);
            trail.addColorStop(0, "rgba(56, 140, 255, 0)");
            trail.addColorStop(.65, "rgba(82, 186, 255, .3)");
            trail.addColorStop(1, "rgba(183, 246, 255, .9)");

            context.strokeStyle = trail;
            context.lineWidth = 1.4;
            context.beginPath();
            context.moveTo(tailX, tailY);
            context.lineTo(meteor.x, meteor.y);
            context.stroke();
            context.shadowColor = "#4acfff";
            context.shadowBlur = 13;
            context.fillStyle = "#d2faff";
            context.beginPath();
            context.arc(meteor.x, meteor.y, 1.6, 0, Math.PI * 2);
            context.fill();
            context.shadowBlur = 0;
        });
    }

    /**
     * Chạy một khung animation khi trang đang hoạt động, giới hạn bước thời gian 0,06 giây rồi đăng ký khung kế tiếp.
     * @param {number} now Thời điểm requestAnimationFrame truyền vào, tính bằng mili giây.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    function tick(now) {
        animationFrame = 0;

        if (paused || document.hidden || !pageActive) {
            return;
        }

        const delta = lastFrameTime ? Math.min((now - lastFrameTime) / 1000, .06) : 0;
        lastFrameTime = now;
        draw(delta);
        animationFrame = window.requestAnimationFrame(tick);
    }

    /**
     * Hủy lịch vẽ cũ, đặt lại mốc thời gian, cập nhật nhãn nút và chạy lại animation nếu không tạm dừng hoặc ẩn trang.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    function syncAnimation() {
        window.cancelAnimationFrame(animationFrame);
        animationFrame = 0;
        lastFrameTime = 0;
        toggle.textContent = paused ? "Bật sao băng" : "Tạm dừng sao băng";
        toggle.setAttribute("aria-label", paused ? "Bật hiệu ứng sao băng" : "Tạm dừng hiệu ứng sao băng");
        toggle.setAttribute("aria-pressed", String(paused));

        if (!paused && !document.hidden && pageActive) {
            animationFrame = window.requestAnimationFrame(tick);
        }
    }

    /**
     * Nhấp nút sao băng đảo trạng thái tạm dừng và đồng bộ lịch animation.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    toggle.addEventListener("click", () => {
        paused = !paused;
        syncAnimation();
    });

    /**
     * Khi tùy chọn giảm chuyển động đổi, cập nhật paused theo trình duyệt và đồng bộ animation.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    reducedMotion.addEventListener("change", () => {
        paused = reducedMotion.matches;
        syncAnimation();
    });

    document.addEventListener("visibilitychange", syncAnimation);

    /**
     * Khi đổi kích thước cửa sổ, gộp các lần thay đổi bằng timer 120 ms trước khi dựng lại canvas.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    window.addEventListener("resize", () => {
        window.clearTimeout(resizeTimer);
        resizeTimer = window.setTimeout(resize, 120);
    });

    /**
     * Khi trang rời trạng thái hiển thị, đánh dấu không hoạt động, hủy timer đổi kích thước và dừng lịch vẽ.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    window.addEventListener("pagehide", () => {
        pageActive = false;
        window.clearTimeout(resizeTimer);
        syncAnimation();
    });

    /**
     * Khi trang được hiển thị lại, đánh dấu hoạt động và đồng bộ animation theo trạng thái tạm dừng.
     * @returns {void} Không trả về giá trị; cập nhật trạng thái hoặc giao diện tại chỗ.
     */
    window.addEventListener("pageshow", () => {
        pageActive = true;
        syncAnimation();
    });

    resize();
    toggle.hidden = false;
    syncAnimation();
})();
