// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

$(document).ready(function () {

    $("#callNextForm").on("submit", function (e) {

        e.preventDefault();

        var form = $(this);
        var button = $("#callNextBtn");
        var message = $("#ajaxMessage");

        button.prop("disabled", true);
        message.html("");

        $.ajax({

            url: form.attr("action"),
            type: "POST",
            data: form.serialize(),

            success: function (response) {

                if (response.success) {

                    message.html(
                        '<div class="alert alert-success">' +
                        response.message +
                        '</div>'
                    );

                    // Refresh dashboard data
                    setTimeout(function () {
                        location.reload();
                    }, 1000);

                }
                else {

                    message.html(
                        '<div class="alert alert-warning">' +
                        response.message +
                        '</div>'
                    );

                    button.prop("disabled", false);
                }
            },

            error: function () {

                message.html(
                    '<div class="alert alert-danger">' +
                    'Something went wrong. Please try again.' +
                    '</div>'
                );

                button.prop("disabled", false);
            }

        });

    });

});
