// Controls the top bar: shows the user's name/role and the Logout link.
(function () {
  'use strict';

  angular.module('studentApp').controller('NavController', ['authService', '$location',
    function (authService, $location) {
      var vm = this;
      vm.isLoggedIn = authService.isLoggedIn;
      vm.user = authService.getUser;
      vm.logout = function () {
        authService.logout();       // delete the token
        $location.path('/login');   // back to the login page
      };
    }]);
})();
