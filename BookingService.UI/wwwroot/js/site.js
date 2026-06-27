// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
function startService(id) {
    $.post('/Provider/StartService', { bookingId: id }, function (res) {
        if (res.success) location.reload();
    });
}

function completeService(id) {
    $.post('/Provider/CompleteService', { id: id }, function (res) {
        if (res.success) location.reload();
    });
}

function cancelBooking(id) {
    $.post('/Provider/CancelBooking', { id: id }, function (res) {
        if (res.success) location.reload();
    });
}