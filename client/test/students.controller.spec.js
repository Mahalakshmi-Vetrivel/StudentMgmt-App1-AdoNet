// Tests for StudentsController + the REAL students.html view:
// API success, API error, and which buttons a Student vs a Teacher can see.
describe('StudentsController', function () {
  var $controller, $compile, $rootScope, $httpBackend, $templateCache;

  beforeEach(module('studentApp'));
  beforeEach(module('templates'));   // the views, preloaded by karma-ng-html2js-preprocessor

  beforeEach(inject(function (_$controller_, _$compile_, _$rootScope_, _$httpBackend_, _$templateCache_) {
    $controller = _$controller_;
    $compile = _$compile_;
    $rootScope = _$rootScope_;
    $httpBackend = _$httpBackend_;
    $templateCache = _$templateCache_;
    localStorage.clear();
  }));

  afterEach(function () { localStorage.clear(); });

  var twoStudents = [
    { id: 1, name: 'Alice', dob: '2005-01-15T00:00:00', email: 'alice@test.com', createdByName: 'Tina' },
    { id: 2, name: 'Bob', dob: '2004-03-02T00:00:00', email: 'bob@test.com', createdByName: 'Tina' }
  ];

  // Logs in as the given role, creates the controller, compiles students.html with it,
  // answers the GET /api/students request, and returns the rendered HTML element.
  function renderPageAs(role, status, body) {
    localStorage.setItem('token', makeFakeToken(role));
    $httpBackend.expectGET('/api/students').respond(status, body);

    var scope = $rootScope.$new();
    var vm = $controller('StudentsController as vm', { $scope: scope }); // sets scope.vm
    var element = $compile('<div>' + $templateCache.get('app/views/students.html') + '</div>')(scope);

    $httpBackend.flush();  // deliver the fake API response
    scope.$digest();       // let AngularJS update the HTML
    return { vm: vm, element: element[0] };
  }

  it('loads the students on success', function () {
    var page = renderPageAs('Teacher', 200, twoStudents);

    expect(page.vm.students.length).toBe(2);
    expect(page.vm.errorMessage).toBe('');
    expect(page.element.querySelectorAll('#students-table tbody tr').length).toBe(2);
  });

  it('shows the API error message on failure', function () {
    var page = renderPageAs('Teacher', 500, { status: 500, message: 'A database error occurred.' });

    expect(page.vm.students.length).toBe(0);
    expect(page.vm.errorMessage).toBe('A database error occurred.');
    expect(page.element.querySelector('#students-error').textContent).toContain('database error');
  });

  it('TEACHER sees Add, Edit and Delete buttons', function () {
    var page = renderPageAs('Teacher', 200, twoStudents);

    expect(page.vm.isTeacher).toBe(true);
    expect(page.element.querySelector('#add-student-btn')).not.toBeNull();
    expect(page.element.querySelectorAll('.edit-btn').length).toBe(2);
    expect(page.element.querySelectorAll('.delete-btn').length).toBe(2);
    expect(page.element.querySelector('#readonly-note')).toBeNull();
  });

  it('STUDENT sees the list but NO Add, Edit or Delete buttons', function () {
    var page = renderPageAs('Student', 200, twoStudents);

    expect(page.vm.isTeacher).toBe(false);
    expect(page.element.querySelectorAll('#students-table tbody tr').length).toBe(2); // can read
    expect(page.element.querySelector('#add-student-btn')).toBeNull();
    expect(page.element.querySelectorAll('.edit-btn').length).toBe(0);
    expect(page.element.querySelectorAll('.delete-btn').length).toBe(0);
    expect(page.element.querySelector('#readonly-note')).not.toBeNull();
  });

  it('save() in add mode POSTs the form (date as yyyy-MM-dd) and reloads the list', function () {
    var page = renderPageAs('Teacher', 200, []);
    page.vm.startAdd();
    page.vm.form = { name: 'Carol', dob: new Date(2006, 4, 9), email: 'carol@test.com' };

    $httpBackend.expectPOST('/api/students', { name: 'Carol', dob: '2006-05-09', email: 'carol@test.com' })
      .respond(201, { id: 3 });
    $httpBackend.expectGET('/api/students').respond(200, [{ id: 3, name: 'Carol' }]);
    page.vm.save();
    $httpBackend.flush();

    expect(page.vm.successMessage).toBe('Student added.');
    expect(page.vm.students.length).toBe(1);
  });

  it('remove() shows the error when the API says 404', function () {
    var page = renderPageAs('Teacher', 200, twoStudents);
    spyOn(window, 'confirm').and.returnValue(true); // auto-click "OK" on the confirm popup

    $httpBackend.expectDELETE('/api/students/1').respond(404, { status: 404, message: 'Student with id 1 was not found.' });
    page.vm.remove(twoStudents[0]);
    $httpBackend.flush();

    expect(page.vm.errorMessage).toContain('not found');
  });
});
