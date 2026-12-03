// Tests for studentService + authInterceptor.
// $httpBackend is a FAKE server from angular-mocks: no real HTTP request leaves the browser.
describe('studentService', function () {
  var studentService, $httpBackend, $location;

  // Load our app module + the preloaded views (so the router never asks $httpBackend for HTML files).
  beforeEach(module('studentApp', 'templates'));

  // inject() gives us the real services; the _x_ underscores are just a naming trick
  beforeEach(inject(function (_studentService_, _$httpBackend_, _$location_) {
    studentService = _studentService_;
    $httpBackend = _$httpBackend_;
    $location = _$location_;
    localStorage.clear();
  }));

  afterEach(function () {
    // Fail the test if an expected request was not made, or a request was not answered.
    $httpBackend.verifyNoOutstandingExpectation();
    $httpBackend.verifyNoOutstandingRequest();
    localStorage.clear();
  });

  it('getAll returns the list of students on success (200)', function () {
    // Arrange
    var fakeStudents = [{ id: 1, name: 'Alice' }, { id: 2, name: 'Bob' }];
    $httpBackend.expectGET('/api/students').respond(200, fakeStudents);
    var result;

    // Act
    studentService.getAll().then(function (data) { result = data; });
    $httpBackend.flush();   // "send" the fake response now

    // Assert
    expect(result.length).toBe(2);
    expect(result[0].name).toBe('Alice');
  });

  it('interceptor adds the Bearer token from localStorage to every request', function () {
    var token = makeFakeToken('Teacher');
    localStorage.setItem('token', token);

    // The 3rd argument checks the request headers.
    $httpBackend.expectGET('/api/students', function (headers) {
      return headers.Authorization === 'Bearer ' + token;
    }).respond(200, []);

    studentService.getAll();
    $httpBackend.flush();
  });

  it('create rejects with the server error on failure (400)', function () {
    var error;
    $httpBackend.expectPOST('/api/students', { name: '', dob: null, email: 'x' })
      .respond(400, { status: 400, message: 'One or more validation errors occurred.' });

    studentService.create({ name: '', dob: null, email: 'x' })
      .catch(function (response) { error = response; });
    $httpBackend.flush();

    expect(error.status).toBe(400);
    expect(error.data.message).toContain('validation');
  });

  it('update and remove call PUT / DELETE with the student id', function () {
    $httpBackend.expectPUT('/api/students/7').respond(204);
    $httpBackend.expectDELETE('/api/students/7').respond(204);

    studentService.update(7, { name: 'A' });
    studentService.remove(7);
    $httpBackend.flush();
  });

  it('a 401 response removes the token and redirects to /login', function () {
    localStorage.setItem('token', makeFakeToken('Teacher'));
    $location.path('/students');
    $httpBackend.expectGET('/api/students').respond(401, { status: 401, message: 'expired' });

    studentService.getAll().catch(angular.noop);
    $httpBackend.flush();

    expect(localStorage.getItem('token')).toBeNull();
    expect($location.path()).toBe('/login');
  });
});
