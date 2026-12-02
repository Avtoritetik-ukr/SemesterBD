let currentAuth = JSON.parse(localStorage.getItem('univ_auth') || 'null');

let cachedDepartments = [];
let cachedTeachers = [];

function editDepartment(id) {
    const d = cachedDepartments.find(x => x.id === id);
    if (!d) return;
    document.getElementById('editDeptId').value = d.id;
    document.getElementById('deptName').value = d.name;
    const btn = document.getElementById('deptSubmitBtn');
    btn.textContent = 'Зберегти';
    btn.className = 'btn btn-success';
    document.getElementById('deptCancelBtn').classList.remove('d-none');
}

function editTeacher(id) {
    const t = cachedTeachers.find(x => x.id === id);
    if (!t) return;
    document.getElementById('editTeacherId').value = t.id;
    document.getElementById('teacherName').value = t.fullName;
    document.getElementById('teacherDegree').value = t.academicDegree;
    document.getElementById('teacherDeptSelect').value = t.departmentId;
    const btn = document.getElementById('teacherSubmitBtn');
    btn.textContent = 'Зберегти';
    btn.className = 'btn btn-success w-100';
    document.getElementById('teacherCancelBtn').classList.remove('d-none');
}

function getHeaders() {
    const headers = { 'Content-Type': 'application/json' };
    if (currentAuth?.role) headers['X-User-Role'] = currentAuth.role;
    return headers;
}

function resetDepartmentForm() {
    document.getElementById('editDeptId').value = '';
    document.getElementById('deptName').value = '';
    const btn = document.getElementById('deptSubmitBtn');
    btn.textContent = 'Додати';
    btn.className = 'btn btn-primary';
    document.getElementById('deptCancelBtn').classList.add('d-none');
}

function resetTeacherForm() {
    document.getElementById('editTeacherId').value = '';
    document.getElementById('teacherName').value = '';
    document.getElementById('teacherDegree').value = '';
    const btn = document.getElementById('teacherSubmitBtn');
    btn.textContent = 'Додати';
    btn.className = 'btn btn-primary w-100';
    document.getElementById('teacherCancelBtn').classList.add('d-none');
}

async function saveDepartment(e) {
    e.preventDefault();
    const id = document.getElementById('editDeptId').value;
    const res = await fetch(id ? `/api/academic/departments/${id}` : '/api/academic/departments', {
        method: id ? 'PUT' : 'POST',
        headers: getHeaders(),
        body: JSON.stringify({ name: document.getElementById('deptName').value })
    });
    const data = await res.json();
    if (!res.ok) return showAlert(data.error, 'danger');
    resetDepartmentForm();
    showAlert(id ? 'Назву кафедри оновлено.' : 'Кафедру додано.');
    await refreshAll();
}

function showAlert(message, type = 'success') {
    const box = document.getElementById('alertBox');
    box.innerHTML = `<div class="alert alert-${type} alert-dismissible fade show">${message}<button type="button" class="btn-close" data-bs-dismiss="alert"></button></div>`;
}

function updateRoleBadge() {
    const badge = document.getElementById('roleBadge');
    if (!currentAuth) {
        badge.className = 'badge text-bg-secondary';
        badge.textContent = 'Гість (тільки перегляд)';
    } else {
        badge.className = currentAuth.role === 'Deanery' ? 'badge text-bg-primary' : 'badge text-bg-success';
        badge.textContent = `${currentAuth.fullName} [${currentAuth.role}]`;
    }
}

function toggleTheme() {
    const html = document.documentElement;
    html.setAttribute('data-bs-theme', html.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark');
}

function quickFill(u, p) {
    document.getElementById('loginUser').value = u;
    document.getElementById('loginPass').value = p;
}

async function login(e) {
    e.preventDefault();
    const res = await fetch('/api/auth/login', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
            username: document.getElementById('loginUser').value,
            password: document.getElementById('loginPass').value
        })
    });
    const data = await res.json();
    if (!res.ok) return showAlert(data.error, 'danger');
    currentAuth = data;
    localStorage.setItem('univ_auth', JSON.stringify(data));
    updateRoleBadge();
    bootstrap.Modal.getInstance(document.getElementById('loginModal')).hide();
    showAlert(`Ви увійшли як ${data.fullName} (${data.role}).`);
}

async function loadOverview() {
    const res = await fetch('/api/analytics/overview');
    const data = await res.json();
    document.getElementById('kpiStudents').textContent = data.totalStudents;
    document.getElementById('kpiTeachers').textContent = data.totalTeachers;
    document.getElementById('kpiCourses').textContent = data.totalCourses;
    document.getElementById('kpiAvg').textContent = data.overallAvg;

    document.getElementById('analyticsBody').innerHTML = data.performance.map(p => `
        <tr>
            <td>${p.fullName}</td>
            <td>${p.groupCode}</td>
            <td>${p.cardNumber || '—'}</td>
            <td>${p.coursesCount}</td>
            <td class="fw-bold">${p.avgGrade}</td>
            <td>${p.earnedCredits}</td>
            <td>${p.debtsCount}</td>
            <td>${p.scholarshipStatus}</td>
        </tr>
    `).join('');

    document.getElementById('topStudentsList').innerHTML = data.topStudents.map(s =>
        `<li class="list-group-item d-flex justify-content-between"><span>${s.fullName} (${s.groupCode})</span><strong>${s.avgGrade}</strong></li>`
    ).join('') || '<li class="list-group-item text-muted">Немає даних</li>';

    document.getElementById('emptyDepartmentsList').innerHTML = data.emptyDepartments.map(d =>
        `<li class="list-group-item">${d}</li>`
    ).join('') || '<li class="list-group-item text-muted">Усі кафедри мають викладачів</li>';
}

async function runSearch() {
    const q = encodeURIComponent(document.getElementById('searchQuery').value);
    const g = encodeURIComponent(document.getElementById('searchGroup').value);
    const m = document.getElementById('searchMode').value;
    const res = await fetch(`/api/students/search?query=${q}&group=${g}&mode=${m}`);
    const data = await res.json();
    document.getElementById('searchMeta').textContent = `Режим: ${data.mode} | Знайдено записів: ${data.count}`;
    document.getElementById('searchResultsBody').innerHTML = data.items.map(s => `
        <tr>
            <td>${s.id}</td>
            <td>${s.fullName}</td>
            <td>${s.groupCode}</td>
            <td>${s.email || '—'}</td>
            <td>${s.studentCard?.cardNumber || '—'}</td>
        </tr>
    `).join('');
}

async function loadStudents() {
    const res = await fetch('/api/students');
    const list = await res.json();
    document.getElementById('studentsBody').innerHTML = list.map(s => `
        <tr>
            <td>${s.id}</td>
            <td>${s.fullName}</td>
            <td>${s.groupCode}</td>
            <td>${s.email || '—'}</td>
            <td>${s.studentCard?.cardNumber || '—'}</td>
            <td>
                <button class="btn btn-sm btn-outline-primary" onclick='editStudent(${JSON.stringify(s)})'>Ред.</button>
                <button class="btn btn-sm btn-outline-danger" onclick="deleteStudent(${s.id})">Вид.</button>
            </td>
        </tr>
    `).join('');

    document.getElementById('gradeStudentSelect').innerHTML = list.map(s =>
        `<option value="${s.id}">${s.fullName} (${s.groupCode})</option>`
    ).join('');
}

function editStudent(s) {
    document.getElementById('editStudentId').value = s.id;
    document.getElementById('stFullName').value = s.fullName;
    document.getElementById('stGroup').value = s.groupCode;
    document.getElementById('stEmail').value = s.email || '';
    document.getElementById('stCard').value = s.studentCard?.cardNumber || '';
}

function resetStudentForm() {
    document.getElementById('editStudentId').value = '';
    document.getElementById('stFullName').value = '';
    document.getElementById('stGroup').value = '';
    document.getElementById('stEmail').value = '';
    document.getElementById('stCard').value = '';
}

async function saveStudent(e) {
    e.preventDefault();
    const id = document.getElementById('editStudentId').value;
    const payload = {
        fullName: document.getElementById('stFullName').value,
        groupCode: document.getElementById('stGroup').value,
        email: document.getElementById('stEmail').value,
        cardNumber: document.getElementById('stCard').value
    };
    const res = await fetch(id ? `/api/students/${id}` : '/api/students', {
        method: id ? 'PUT' : 'POST',
        headers: getHeaders(),
        body: JSON.stringify(payload)
    });
    const data = await res.json();
    if (!res.ok) return showAlert(data.error, 'danger');
    resetStudentForm();
    showAlert('Дані студента збережено.');
    await refreshAll();
}

async function deleteStudent(id) {
    const res = await fetch(`/api/students/${id}`, { method: 'DELETE', headers: getHeaders() });
    if (!res.ok) {
        const data = await res.json();
        return showAlert(data.error, 'danger');
    }
    showAlert('Студента видалено.');
    await refreshAll();
}

async function loadAcademic() {
    const [depts, teachers, courses, grades] = await Promise.all([
        fetch('/api/academic/departments').then(r => r.json()),
        fetch('/api/academic/teachers').then(r => r.json()),
        fetch('/api/academic/courses').then(r => r.json()),
        fetch('/api/academic/grades').then(r => r.json())
    ]);

    cachedDepartments = depts;
    cachedTeachers = teachers;

    document.getElementById('departmentsBody').innerHTML = depts.map(d => `
        <tr>
            <td>${d.id}</td>
            <td>${d.name}</td>
            <td class="text-end text-nowrap">
                <button class="btn btn-sm btn-outline-primary" onclick="editDepartment(${d.id})">Ред.</button>
                <button class="btn btn-sm btn-outline-danger" onclick="deleteEntity('departments', ${d.id})">✕</button>
            </td>
        </tr>
    `).join('');

    document.getElementById('teacherDeptSelect').innerHTML = depts.map(d => `<option value="${d.id}">${d.name}</option>`).join('');

    document.getElementById('teachersBody').innerHTML = teachers.map(t => `
        <tr>
            <td>${t.id}</td>
            <td>${t.fullName}</td>
            <td>${t.academicDegree}</td>
            <td>${t.department?.name || ''}</td>
            <td class="text-end text-nowrap">
                <button class="btn btn-sm btn-outline-primary" onclick="editTeacher(${t.id})">Ред.</button>
                <button class="btn btn-sm btn-outline-danger" onclick="deleteEntity('teachers', ${t.id})">✕</button>
            </td>
        </tr>
    `).join('');

    document.getElementById('courseTeacherSelect').innerHTML = teachers.map(t => `<option value="${t.id}">${t.fullName}</option>`).join('');

    document.getElementById('coursesBody').innerHTML = courses.map(c => `
        <tr><td>${c.id}</td><td>${c.title}</td><td>${c.credits}</td><td>${c.teacher?.fullName || ''}</td>
        <td><button class="btn btn-sm btn-outline-danger" onclick="deleteEntity('courses', ${c.id})">✕</button></td></tr>
    `).join('');

    document.getElementById('gradeCourseSelect').innerHTML = courses.map(c => `<option value="${c.id}">${c.title}</option>`).join('');

    document.getElementById('gradesBody').innerHTML = grades.map(g => `
        <tr><td>${g.student?.fullName || g.studentId}</td><td>${g.course?.title || g.courseId}</td><td>${g.enrollmentDate}</td><td class="fw-bold">${g.grade ?? '—'}</td></tr>
    `).join('');
}

async function addDepartment(e) {
    e.preventDefault();
    const res = await fetch('/api/academic/departments', {
        method: 'POST', headers: getHeaders(),
        body: JSON.stringify({ name: document.getElementById('deptName').value })
    });
    const data = await res.json();
    if (!res.ok) return showAlert(data.error, 'danger');
    document.getElementById('deptName').value = '';
    await refreshAll();
}

async function addTeacher(e) {
    e.preventDefault();
    const res = await fetch('/api/academic/teachers', {
        method: 'POST', headers: getHeaders(),
        body: JSON.stringify({
            fullName: document.getElementById('teacherName').value,
            academicDegree: document.getElementById('teacherDegree').value,
            departmentId: Number(document.getElementById('teacherDeptSelect').value)
        })
    });
    const data = await res.json();
    if (!res.ok) return showAlert(data.error, 'danger');
    document.getElementById('teacherName').value = '';
    document.getElementById('teacherDegree').value = '';
    await refreshAll();
}

async function addCourse(e) {
    e.preventDefault();
    const res = await fetch('/api/academic/courses', {
        method: 'POST', headers: getHeaders(),
        body: JSON.stringify({
            title: document.getElementById('courseTitle').value,
            credits: Number(document.getElementById('courseCredits').value),
            teacherId: Number(document.getElementById('courseTeacherSelect').value)
        })
    });
    const data = await res.json();
    if (!res.ok) return showAlert(data.error, 'danger');
    document.getElementById('courseTitle').value = '';
    await refreshAll();
}

async function deleteEntity(type, id) {
    const res = await fetch(`/api/academic/${type}/${id}`, { method: 'DELETE', headers: getHeaders() });
    if (!res.ok) {
        const data = await res.json();
        return showAlert(data.error, 'danger');
    }
    await refreshAll();
}

async function saveGrade(e) {
    e.preventDefault();
    const res = await fetch('/api/academic/grades', {
        method: 'POST', headers: getHeaders(),
        body: JSON.stringify({
            studentId: Number(document.getElementById('gradeStudentSelect').value),
            courseId: Number(document.getElementById('gradeCourseSelect').value),
            grade: Number(document.getElementById('gradeValue').value)
        })
    });
    const data = await res.json();
    if (!res.ok) return showAlert(data.error, 'danger');
    showAlert(data.message);
    await refreshAll();
}

async function saveTeacher(e) {
    e.preventDefault();
    const id = document.getElementById('editTeacherId').value;
    const res = await fetch(id ? `/api/academic/teachers/${id}` : '/api/academic/teachers', {
        method: id ? 'PUT' : 'POST',
        headers: getHeaders(),
        body: JSON.stringify({
            fullName: document.getElementById('teacherName').value,
            academicDegree: document.getElementById('teacherDegree').value,
            departmentId: Number(document.getElementById('teacherDeptSelect').value)
        })
    });
    const data = await res.json();
    if (!res.ok) return showAlert(data.error, 'danger');
    resetTeacherForm();
    showAlert(id ? 'Дані викладача оновлено.' : 'Викладача додано.');
    await refreshAll();
}

async function loadAuditLogs() {
    const res = await fetch('/api/analytics/audit-logs');
    const logs = await res.json();
    document.getElementById('auditBody').innerHTML = logs.map(l => `
        <tr><td>${l.logId}</td><td>${l.studentId}</td><td>${l.courseId}</td><td>${l.oldGrade ?? 'NULL'}</td><td class="fw-bold">${l.newGrade}</td><td>${new Date(l.changedAt).toLocaleString('uk-UA')}</td></tr>
    `).join('');
}

async function exportData() {
    const res = await fetch('/api/analytics/export');
    const data = await res.json();
    const blob = new Blob([JSON.stringify(data, null, 2)], { type: 'application/json' });
    const a = document.createElement('a');
    a.href = URL.createObjectURL(blob);
    a.download = 'university_backup.json';
    a.click();
}

async function importData(e) {
    const file = e.target.files[0];
    if (!file) return;
    const text = await file.text();
    const res = await fetch('/api/analytics/import', {
        method: 'POST', headers: { 'Content-Type': 'application/json' }, body: text
    });
    const data = await res.json();
    if (!res.ok) return showAlert(data.error, 'danger');
    showAlert(data.message);
    await refreshAll();
}

async function refreshAll() {
    await Promise.all([loadOverview(), runSearch(), loadStudents(), loadAcademic(), loadAuditLogs()]);
}

updateRoleBadge();
refreshAll();