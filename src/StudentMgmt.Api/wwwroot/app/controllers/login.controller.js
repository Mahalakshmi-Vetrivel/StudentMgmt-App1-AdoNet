(function () {
  'use strict';

  angular.module('studentApp').controller('LoginController', ['authService', 'apiError', '$location',
    function (authService, apiError, $location) {
      var vm = this;
      vm.email = '';
      vm.password = '';
      vm.errorMessage = '';
      vm.busy = false;
      // After registering, RegisterController sends us to /login?registered=true
      vm.justRegistered = $location.search().registered === 'true';

      vm.login = function (form) {
        if (form && form.$invalid) return;          // browser-side check first
        vm.busy = true;
        vm.errorMessage = '';
        authService.login(vm.email, vm.password)
          .then(function () {
            $location.search('registered', null);    // clean the URL
            $location.path('/students');
          })
          .catch(function (response) {
            vm.errorMessage = apiError.message(response, 'Login failed.');
          })
          .finally(function () { vm.busy = false; });
      };
    }]);
})();
