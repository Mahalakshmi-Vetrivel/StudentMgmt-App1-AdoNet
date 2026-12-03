// HTTP INTERCEPTOR: code that runs for EVERY $http request/response.
//  - request:       adds "Authorization: Bearer <token>" automatically
//  - responseError: on 401 (token missing/expired) -> remove token and go to /login
(function () {
  'use strict';

  angular.module('studentApp')
    .factory('authInterceptor', ['$q', '$window', '$location', function ($q, $window, $location) {
      // Note: we read localStorage directly instead of injecting authService,
      // because authService needs $http and $http needs this interceptor (circular dependency).
      return {
        request: function (config) {
          var token = $window.localStorage.getItem('token');
          if (token) {
            config.headers = config.headers || {};
            config.headers.Authorization = 'Bearer ' + token;
          }
          return config;
        },

        responseError: function (rejection) {
          var url = (rejection.config && rejection.config.url) || '';
          // A 401 from /auth/login just means "wrong password" - let the login page show it.
          if (rejection.status === 401 && url.indexOf('/auth/') === -1) {
            $window.localStorage.removeItem('token');
            $location.path('/login');
          }
          return $q.reject(rejection); // keep the error flowing to the caller
        }
      };
    }])

    // Register the interceptor with $http.
    .config(['$httpProvider', function ($httpProvider) {
      $httpProvider.interceptors.push('authInterceptor');
    }]);
})();
