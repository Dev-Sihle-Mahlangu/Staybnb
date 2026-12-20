// Live price preview on the property details page.
// The server recalculates the price when the booking is submitted; this is display only.
(function () {
    var widget = document.getElementById("bookingWidget");
    if (!widget) return;

    var quoteUrl = widget.getAttribute("data-quote-url");
    var propertyId = widget.getAttribute("data-property-id");
    var checkIn = document.getElementById("CheckInDate");
    var checkOut = document.getElementById("CheckOutDate");
    var box = document.getElementById("priceBreakdown");
    var errorBox = document.getElementById("quoteError");
    var guests = document.getElementById("GuestCount");
    var minus = document.getElementById("guestMinus");
    var plus = document.getElementById("guestPlus");
    var maxGuests = parseInt(widget.getAttribute("data-max-guests"), 10) || 1;

    function setText(id, value) {
        var el = document.getElementById(id);
        if (el) el.textContent = value;
    }

    function refresh() {
        if (!checkIn.value || !checkOut.value) return;
        var url = quoteUrl + "?id=" + encodeURIComponent(propertyId) +
            "&checkIn=" + encodeURIComponent(checkIn.value) +
            "&checkOut=" + encodeURIComponent(checkOut.value);

        fetch(url, { headers: { "Accept": "application/json" } })
            .then(function (r) { return r.json(); })
            .then(function (q) {
                if (q.error) {
                    box.classList.add("d-none");
                    errorBox.textContent = q.error;
                    errorBox.classList.remove("d-none");
                    return;
                }
                errorBox.classList.add("d-none");
                setText("qNightsLabel", q.pricePerNight + " x " + q.nights + (q.nights === 1 ? " night" : " nights"));
                setText("qSubtotal", q.subtotal);
                setText("qCleaning", q.cleaningFee);
                setText("qService", q.serviceFee);
                setText("qTotal", q.total);
                box.classList.remove("d-none");
            })
            .catch(function () { /* the server still validates on submit */ });
    }

    // Keep check-out after check-in.
    checkIn.addEventListener("change", function () {
        if (checkIn.value && (!checkOut.value || checkOut.value <= checkIn.value)) {
            var d = new Date(checkIn.value);
            d.setDate(d.getDate() + 1);
            checkOut.value = d.toISOString().slice(0, 10);
        }
        if (checkIn.value) {
            var min = new Date(checkIn.value);
            min.setDate(min.getDate() + 1);
            checkOut.min = min.toISOString().slice(0, 10);
        }
        refresh();
    });
    checkOut.addEventListener("change", refresh);

    if (minus && plus && guests) {
        minus.addEventListener("click", function () {
            guests.value = Math.max(1, (parseInt(guests.value, 10) || 1) - 1);
        });
        plus.addEventListener("click", function () {
            guests.value = Math.min(maxGuests, (parseInt(guests.value, 10) || 1) + 1);
        });
    }

    refresh();
})();
