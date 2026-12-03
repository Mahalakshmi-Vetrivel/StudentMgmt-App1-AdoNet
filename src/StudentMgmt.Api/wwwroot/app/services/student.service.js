// studentService: the ONLY place that knows the student API URLs.
// Controllers call these functions instead of using $http directly.
(function () {
  'use strict';

  angular.module('studentApp').factory('studentService', ['$http', 'API_URL', function ($http, API_URL) {
    var url = API_URL + '/students';

    return {
      // GET /api/students -> array of students
      getAll: function () {
        return $http.get(url).then(function (response) { return response.data; });
      },
      // POST /api/students -> the created student (201)
      create: function (student) {
        return $http.post(url, student).then(function (response) { return response.data; });
      },
      // PUT /api/students/{id} -> 204 No Content
      update: function (id, student) {
        return $http.put(url + '/' + id, student);
      },
      // DELETE /api/students/{id} -> 204 No Content
      remove: function (id) {
        return $http.delete(url + '/' + id);
      }
    };
  }]);
})();
