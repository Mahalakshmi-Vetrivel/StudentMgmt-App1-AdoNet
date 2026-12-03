// StudentsController: the students page.
//  - everyone who is logged in sees the list
//  - only a Teacher (vm.isTeacher) sees Add / Edit / Delete (the view uses ng-if="vm.isTeacher")
//  - the API ALSO checks the role, so hiding buttons is for convenience, not security.
(function () {
  'use strict';

  angular.module('studentApp').controller('StudentsController',
    ['studentService', 'authService', 'apiError', '$filter', '$window',
      function (studentService, authService, apiError, $filter, $window) {
        var vm = this;

        vm.students = [];
        vm.loading = false;
        vm.errorMessage = '';
        vm.successMessage = '';
        vm.isTeacher = authService.isTeacher();   // decides which buttons are shown
        vm.showForm = false;
        vm.editingId = null;                      // null = adding, number = editing that student
        vm.form = emptyForm();
        vm.today = $filter('date')(new Date(), 'yyyy-MM-dd');

        function emptyForm() {
          return { name: '', dob: null, email: '' };
        }

        // "2005-01-15T00:00:00" (from API) -> Date object (for <input type="date">)
        function toDate(value) {
          var parts = value.substring(0, 10).split('-');
          return new Date(+parts[0], +parts[1] - 1, +parts[2]); // month is 0-based in JavaScript
        }

        // Body sent to POST / PUT
        function toRequest(form) {
          return { name: form.name, dob: $filter('date')(form.dob, 'yyyy-MM-dd'), email: form.email };
        }

        function showError(response, fallback) {
          vm.successMessage = '';
          vm.errorMessage = apiError.message(response, fallback);
        }

        // ---------- READ
        vm.load = function () {
          vm.loading = true;
          return studentService.getAll()
            .then(function (students) {
              vm.students = students;
              vm.errorMessage = '';
            })
            .catch(function (response) {
              vm.students = [];
              showError(response, 'Could not load students.');
            })
            .finally(function () { vm.loading = false; });
        };

        // ---------- form helpers
        vm.startAdd = function () {
          vm.editingId = null;
          vm.form = emptyForm();
          vm.showForm = true;
        };

        vm.startEdit = function (student) {
          vm.editingId = student.id;
          vm.form = { name: student.name, dob: toDate(student.dob), email: student.email };
          vm.showForm = true;
        };

        vm.cancel = function () {
          vm.showForm = false;
          vm.editingId = null;
        };

        // ---------- CREATE / UPDATE
        vm.save = function (form) {
          if (form && form.$invalid) return;
          var request = toRequest(vm.form);
          var call = vm.editingId === null
            ? studentService.create(request)
            : studentService.update(vm.editingId, request);
          var successText = vm.editingId === null ? 'Student added.' : 'Student updated.';

          return call
            .then(function () {
              vm.showForm = false;
              vm.editingId = null;
              vm.errorMessage = '';
              vm.successMessage = successText;
              return vm.load(); // refresh the table
            })
            .catch(function (response) { showError(response, 'Could not save the student.'); });
        };

        // ---------- DELETE
        vm.remove = function (student) {
          if (!$window.confirm('Delete ' + student.name + '?')) return;
          return studentService.remove(student.id)
            .then(function () {
              vm.successMessage = 'Student deleted.';
              vm.errorMessage = '';
              return vm.load();
            })
            .catch(function (response) { showError(response, 'Could not delete the student.'); });
        };

        vm.load(); // load the list when the page opens
      }]);
})();
