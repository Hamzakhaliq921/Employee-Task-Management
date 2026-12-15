document.addEventListener("DOMContentLoaded", function () {
    document.querySelectorAll("table").forEach(function (table) {
        table.classList.add("responsive-table");
        const headers = Array.from(table.querySelectorAll("thead th"))
            .map(th => th.textContent.trim());
        table.querySelectorAll("tbody tr").forEach(function (tr) {
            const skip = tr.classList.contains("st-row");
            Array.from(tr.children).forEach(function (td, i) {
                td.setAttribute("data-label", skip ? "" : (headers[i] || ""));
            });
        });
    });
});