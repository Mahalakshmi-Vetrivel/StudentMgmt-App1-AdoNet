(function () {
  'use strict';

  angular.module('studentApp').controller('RegisterController', ['authService', 'apiError', '$location', '$filter',
    function (authService, apiError, $location, $filter) {
      var vm = this;
      vm.form = { name: '', dob: null, designation: 'Student', email: '', password: '' };
      vm.errorMessage = '';
      vm.busy = false;
      vm.today = $filter('date')(new Date(), 'yyyy-MM-dd'); // used as max="" on the date input

      vm.register = function (form) {
        if (form && form.$invalid) return;
        vm.busy = true;
        vm.errorMessage = '';

        // <input type="date"> gives a Date object; the API wants "yyyy-MM-dd".
        var body = angular.extend({}, vm.form, { dob: $filter('date')(vm.form.dob, 'yyyy-MM-dd') });

        authService.register(body)
          .then(function () {
            $location.path('/login').search('registered', 'true');
          })
          .catch(function (response) {
            vm.errorMessage = apiError.message(response, 'Registration failed.');
          })
          .finally(function () { vm.busy = false; });
      };
    }]);
})();
