
$("#success-alert").fadeTo(10000, 1000).slideUp(1000, function () {
    $("#success-alert").slideUp(1000)
});

$("#update-alert").fadeTo(10000, 1000).slideUp(500, function () {
    $("#update-alert").slideUp(1000)
});

$("#delete-alert").fadeTo(10000, 1000).slideUp(1000, function () {
    $("#delete-alert").slideUp(1000)
});

$("#invalid-alert").fadeTo(100000, 1000).slideUp(1000, function () {
    $("#invalid-alert").slideUp(1000)
});

//$(document).ready(function() {
//  $("#success-alert").hide();
//  $("#myWish").click(function showAlert() {
//	$("#success-alert").fadeTo(2000, 500).slideUp(500, function() {
//	  $("#success-alert").slideUp(500);
//	});
//  });
//});