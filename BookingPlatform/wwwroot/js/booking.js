// Chọn ngày -> gọi /Booking/Slots lấy giờ trống -> hiển thị nút giờ.
// data-mode="link":   mỗi giờ là 1 link sang trang xác nhận (luồng đặt mới)
// data-mode="select": mỗi giờ là 1 radio trong form (đổi giờ hẹn)
(function () {
    const root = document.getElementById('slot-picker');
    if (!root) return;

    const list = document.getElementById('slot-list');
    const submit = document.getElementById('slot-submit');
    const days = root.querySelectorAll('.day[data-date]');
    const mode = root.dataset.mode || 'link';

    function message(text) {
        list.innerHTML = '';
        const p = document.createElement('p');
        p.className = 'text-muted small mb-0';
        p.textContent = text;
        list.appendChild(p);
    }

    async function load(date) {
        message('Đang tải khung giờ...');
        if (submit) submit.disabled = true;

        const params = new URLSearchParams({
            serviceId: root.dataset.service,
            specialistId: root.dataset.specialist,
            date: date
        });
        if (root.dataset.exclude) params.append('excludeBookingId', root.dataset.exclude);

        try {
            const res = await fetch(root.dataset.slotsUrl + '?' + params.toString());
            if (!res.ok) throw new Error(res.status);
            const slots = await res.json();

            if (slots.length === 0) {
                message('Ngày này đã kín lịch hoặc chuyên viên nghỉ. Bạn thử chọn ngày khác.');
                return;
            }

            list.innerHTML = '';
            slots.forEach(function (s) {
                if (mode === 'select') {
                    const label = document.createElement('label');
                    label.className = 'slot';
                    const input = document.createElement('input');
                    input.type = 'radio';
                    input.name = 'newStartAt';
                    input.value = s.value;
                    input.addEventListener('change', function () {
                        list.querySelectorAll('.slot').forEach(x => x.classList.remove('picked'));
                        label.classList.add('picked');
                        if (submit) submit.disabled = false;
                    });
                    label.appendChild(input);
                    label.appendChild(document.createTextNode(s.label));
                    list.appendChild(label);
                } else {
                    const a = document.createElement('a');
                    a.className = 'slot';
                    a.textContent = s.label;
                    const url = root.dataset.confirmUrl;
                    a.href = url + (url.indexOf('?') >= 0 ? '&' : '?') + 'startAt=' + encodeURIComponent(s.value);
                    list.appendChild(a);
                }
            });
        } catch (e) {
            message('Không tải được khung giờ. Vui lòng thử lại.');
        }
    }

    days.forEach(function (d) {
        d.addEventListener('click', function () {
            days.forEach(x => x.classList.remove('active'));
            d.classList.add('active');
            load(d.dataset.date);
        });
    });

    if (days.length) days[0].click();
})();
