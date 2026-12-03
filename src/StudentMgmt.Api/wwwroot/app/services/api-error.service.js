// Turns an $http error response into ONE readable sentence for the user.
// The API always answers errors as { status, message, errors }.
(function () {
  'use strict';

  angular.module('studentApp').factory('apiError', function () {
    return {
      message: function (response, fallback) {
        var data = response && response.data;
        if (!data || !data.message) {
          // status -1 / 0 = the request never reached the server (API not running).
          return fallback || 'Something went wrong. Is the API running?';
        }
        var text = data.message;
        // Add the field validation messages, e.g. "Email is not a valid email address."
        if (data.errors) {
          var details = [];
          Object.keys(data.errors).forEach(function (field) {
            details = details.concat(data.errors[field]);
          });
          if (details.length) text += ' ' + details.join(' ');
        }
        return text;
      }
    };
  });
})();
