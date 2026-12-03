// The AngularJS MODULE = the container for our whole app.
// ['ngRoute'] = we depend on the routing module (pages in the URL after #!).
(function () {
  'use strict';

  angular.module('studentApp', ['ngRoute'])

    // Base URL of the API. Relative, because IIS Express serves the API and this page together.
    .constant('API_URL', '/api')

    // ROUTES: which view + controller belongs to which URL.
    .config(['$routeProvider', function ($routeProvider) {
      $routeProvider
        .when('/login', {
          templateUrl: 'app/views/login.html',
          controller: 'LoginController',
          controllerAs: 'vm'                       // in the HTML we write vm.something
        })
        .when('/register', {
          templateUrl: 'app/views/register.html',
          controller: 'RegisterController',
          controllerAs: 'vm'
        })
        .when('/students', {
          templateUrl: 'app/views/students.html',
          controller: 'StudentsController',
          controllerAs: 'vm',
          requiresLogin: true                      // our own flag, checked in .run() below
        })
        .otherwise({ redirectTo: '/students' });
    }])

    // ROUTE GUARD: runs before every page change. Not logged in -> go to /login.
    .run(['$rootScope', '$location', 'authService', function ($rootScope, $location, authService) {
      $rootScope.$on('$routeChangeStart', function (event, next) {
        if (next && next.requiresLogin && !authService.isLoggedIn()) {
          event.preventDefault();
          $location.path('/login');
        }
      });
    }]);
})();
