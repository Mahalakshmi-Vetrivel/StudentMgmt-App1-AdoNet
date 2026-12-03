// authService: register, login, logout and "who is logged in?".
// The JWT is kept in localStorage so it survives a page refresh.
(function () {
  'use strict';

  angular.module('studentApp').factory('authService', ['$http', '$window', 'API_URL',
    function ($http, $window, API_URL) {
      var TOKEN_KEY = 'token';

      // Reads the middle part (payload) of a JWT: header.PAYLOAD.signature
      // It is Base64URL-encoded JSON, e.g. { "sub":"1", "name":"Tina", "role":"Teacher", "exp":1764... }
      function decodePayload(token) {
        try {
          var base64 = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
          while (base64.length % 4) base64 += '=';                   // add missing padding
          var binary = $window.atob(base64);
          // Convert the bytes to a UTF-8 string so names like "José" decode correctly.
          var json = decodeURIComponent(binary.split('').map(function (c) {
            return '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2);
          }).join(''));
          return JSON.parse(json);
        } catch (e) {
          return null;                                               // not a valid token
        }
      }

      function getToken() {
        return $window.localStorage.getItem(TOKEN_KEY);
      }

      // Returns { id, name, email, role } of the logged-in user, or null.
      function getUser() {
        var token = getToken();
        if (!token) return null;
        var payload = decodePayload(token);
        // "exp" is in SECONDS since 1970; Date.now() is in milliseconds.
        if (!payload || (payload.exp && payload.exp * 1000 < Date.now())) return null;
        return { id: payload.sub, name: payload.name, email: payload.email, role: payload.role };
      }

      return {
        register: function (user) {
          return $http.post(API_URL + '/auth/register', user).then(function (response) {
            return response.data;
          });
        },

        login: function (email, password) {
          return $http.post(API_URL + '/auth/login', { email: email, password: password })
            .then(function (response) {
              $window.localStorage.setItem(TOKEN_KEY, response.data.token); // save the JWT
              return response.data;
            });
        },

        // Logout = simply forget the token (JWTs are not stored on the server).
        logout: function () {
          $window.localStorage.removeItem(TOKEN_KEY);
        },

        getToken: getToken,
        getUser: getUser,
        isLoggedIn: function () { return getUser() !== null; },
        isTeacher: function () {
          var user = getUser();
          return !!user && user.role === 'Teacher';
        }
      };
    }]);
})();
