# Attendance Flow

## Main files

Backend:

- `backend/FlowerShop.Api/Controllers/AttendanceController.cs`
- `backend/FlowerShop.Application/Services/AttendanceService.cs`
- `backend/FlowerShop.Application/Repositories/IAttendanceRepository.cs`
- `backend/FlowerShop.Infrastructure/Repositories/AttendanceRepository.cs`
- `backend/FlowerShop.Domain/Entities/Attendance.cs`
- `backend/FlowerShop.Application/Dtos/AttendanceDtos.cs`
- `backend/FlowerShop.Infrastructure/Persistence/AppDbContext.cs`
- `backend/FlowerShop.Infrastructure/Persistence/DbBootstrapper.cs`

Frontend:

- `frontend/pages/attendance.vue`
- `frontend/layouts/default.vue`
- `frontend/pages/users.vue`

## Data model

Attendance fields:

- `Id`
- `EmployeeId`
- `WorkDate`
- `ArrivedAt`
- `LeftAt`
- `WorkedMinutes`
- `Note`
- `IsDeleted`
- `CreatedAt`
- `UpdatedAt`

`EmployeeId` points to `Users.Id` because staff accounts are the current employee model in this codebase.

## Permissions

Backend endpoint route:

- `/api/attendance`

Permission:

- Requires `attendance`, unless role is `Admin`.
- Updating requires `attendance-edit`, unless role is `Admin`.
- Deleting requires `attendance-delete`, unless role is `Admin`.

The frontend navigation uses the same `attendance` permission key.

## Create attendance

Endpoint:

- `POST /api/attendance`

Required:

- `employeeId`
- `workDate`
- `arrivedAt`
- `leftAt`

Rules:

- Employee must be an active user.
- When the logged-in role is `Staff`, the backend always uses that account's user id as `employeeId`, regardless of the request payload.
- `leftAt` must be later than `arrivedAt`.
- One non-deleted record is allowed per employee per work date.
- `workedMinutes` is calculated by the backend as `leftAt - arrivedAt`.

## Update attendance

Endpoint:

- `PUT /api/attendance/{id}`

Editable fields:

- `arrivedAt`
- `leftAt`
- `note`

Rules:

- Employee and work date are not editable.
- Updating time fields recalculates `workedMinutes`.
- Requires `attendance-edit`, unless role is `Admin`.

## Delete attendance

Endpoint:

- `DELETE /api/attendance/{id}`

Behavior:

- Soft deletes the record by setting `IsDeleted = true`.
- Deleted records are excluded from list and report endpoints.
- Requires `attendance-delete`, unless role is `Admin`.

## Frontend employee selection

- When the logged-in role is `Staff`, the create form automatically selects the user row whose username matches the logged-in account.
- The employee selector is disabled for `Staff`, so staff cannot choose another employee.
- Edit and delete actions are only displayed when the current user has the matching action permission or role `Admin`.

## List attendance

Endpoint:

- `GET /api/attendance`

Filters:

- `keyword`
- `employeeId`
- `fromDate`
- `toDate`

Paging:

- `page`
- `pageSize`

Sorting:

- `sortBy`
- `sortDirection`

List rows include date, employee, arrived time, left time, worked minutes/hours, and note.

PostgreSQL indexes cover the active employee/work-date uniqueness rule, active work-date sorting, active employee filtering, and monthly report date ranges. Date filters use range comparisons so the indexes can be used.

## Monthly report

Endpoint:

- `GET /api/attendance/monthly-report`

Inputs:

- `month`
- `year`

Output by employee:

- Working days: count of non-deleted attendance records in the month.
- Worked minutes: sum of `WorkedMinutes`.
- Worked hours: worked minutes divided by 60, rounded to 2 decimal places.
