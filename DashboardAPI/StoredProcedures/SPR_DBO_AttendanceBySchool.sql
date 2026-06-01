CREATE OR ALTER PROCEDURE [dbo].[SPR_DBO_AttendanceBySchool]
	@AcademicYear VARCHAR(5)
AS
BEGIN
	SET XACT_ABORT, NOCOUNT ON;

	--DECLARE @AcademicYear VARCHAR(5) = '25/26'

	--Register Session Dates - Planned and Ad-Hoc
	DROP TABLE IF EXISTS #RegisterSessionDates
	SELECT
		REG.RegisterID,
		RSES.RegisterSessionID,
		RSES.Date,
		RSES.StartTime,
		RSES.EndTime,
		RSES.Duration
		INTO #RegisterSessionDates
	FROM ProSolution.dbo.Register REG
	INNER JOIN ProSolution.dbo.RegisterSession RSES
		ON RSES.RegisterID = REG.RegisterID
	WHERE
		REG.AcademicYearID = @AcademicYear
	UNION

	SELECT
		REGSC.RegisterID,
		RegisterSessionID = 0 - REGSC.RegisterScheduleID,
		REGSC.Date,
		REGSC.StartTime,
		REGSC.EndTime,
		REGSC.Duration
	FROM ProSolution.dbo.Register REG
	INNER JOIN ProSolution.dbo.RegisterSchedule REGSC
		ON REGSC.RegisterID = REG.RegisterID
	WHERE
		REG.AcademicYearID = @AcademicYear


	--Register Sessions - Planned and Ad-Hoc
	DROP TABLE IF EXISTS #RegisterSession
	SELECT
		RSES.RegisterID,
		RegisterSessionID = MAX ( RSES.RegisterSessionID ),
		SessionNo = 
			ROW_NUMBER () OVER (
				PARTITION BY
					RSES.RegisterID
				ORDER BY
					RSES.Date,
					RSES.StartTime
			),
		RSES.Date,
		RSES.StartTime,
		EndTime = MAX ( RSES.EndTime ),
		Duration = MAX ( RSES.Duration )
		INTO #RegisterSession
	FROM #RegisterSessionDates RSES
	--WHERE
	--	RSES.RegisterID = 199179
	GROUP BY
		RSES.RegisterID,
		RSES.Date,
		RSES.StartTime
	--ORDER BY
	--	RSES.Date

	ALTER TABLE #RegisterSession
	ALTER COLUMN RegisterID INT NOT NULL
	ALTER TABLE #RegisterSession
	ALTER COLUMN RegisterSessionID INT NOT NULL
	ALTER TABLE #RegisterSession
	ALTER COLUMN SessionNo INT NOT NULL
	ALTER TABLE #RegisterSession
	ADD PRIMARY KEY (RegisterID, RegisterSessionID, SessionNo);



	--Attendance (Change Columns As Needed)
	DROP TABLE IF EXISTS #AttendData
	SELECT
		AcademicYearID = SD.AcademicYearID,
		StudentDetailID = SD.StudentDetailID,
		StudentRef = RTRIM ( SD.RefNo ),
		SchoolCode = RTRIM ( SCH.Code ),
		SchoolName = SCH.Name,
		Colour = '#7008E7',
		CourseCode = CRS.Code,
		LessonID = RSES.RegisterSessionID,
		IsLessonToDate = CASE WHEN CAST ( RSES.Date AS DATE ) <= CAST ( GETDATE() AS DATE ) THEN 'Y' ELSE 'N' END,
		SlotID = RSES.RegisterSessionID,
		Marked = CASE WHEN RM.MarkTypeID IS NOT NULL AND CAST ( RSES.Date AS DATE ) <= CAST ( GETDATE() AS DATE ) THEN 1 ELSE 0 END,
		Unmarked = CASE WHEN RM.MarkTypeID IS NULL AND CAST ( RSES.Date AS DATE ) <= CAST ( GETDATE() AS DATE ) THEN 1 ELSE 0 END,
		--Change to COALESCE ( MTS.MarkTypeStatusID, 0 ) to count missing marks as possible
		Possible = CASE WHEN COALESCE ( MTS.MarkTypeStatusID, 2 ) <> 2 AND CAST ( RSES.Date AS DATE ) <= CAST ( GETDATE() AS DATE ) THEN 1 ELSE 0 END,
		Present = CASE WHEN MTS.MarkTypeStatusID = 1 THEN 1 ELSE 0 END,
		Absent = CASE WHEN MTS.MarkTypeStatusID = 0 THEN 1 ELSE 0 END,
		Neutral = CASE WHEN MTS.MarkTypeStatusID = 2 THEN 1 ELSE 0 END,
		--NeutralNonDefault = SUM ( CASE WHEN MTS.MarkTypeStatusID = 2 AND DEF.DefaultNeutralMark IS NULL THEN 1 ELSE 0 END ),
		AuthAbsence = CASE WHEN MT.IsAuthorisedAbsence = 1 THEN 1 ELSE 0 END,
		Late = CASE WHEN MT.IsLate = 1 THEN 1 ELSE 0 END
		INTO #AttendData
	FROM ProSolution.dbo.StudentDetail SD
	INNER JOIN ProSolution.dbo.Enrolment ENR
		ON ENR.StudentDetailID = SD.StudentDetailID
	INNER JOIN ProSolution.dbo.Offering CRS
		ON CRS.OfferingID = ENR.OfferingID
	INNER JOIN ProSolution.dbo.CollegeLevel SCH
		ON SCH.SID = CRS.SID
	INNER JOIN ProSolution.dbo.RegisterStudent REGS
		ON REGS.EnrolmentID = ENR.EnrolmentID
	INNER JOIN ProSolution.dbo.Register REG
		ON REG.RegisterID = REGS.RegisterID
	INNER JOIN #RegisterSession RSES
		ON RSES.RegisterID = REG.RegisterID
	LEFT JOIN ProSolution.dbo.RegisterMark AS RM 
		ON RM.RegisterSessionID = RSES.RegisterSessionID
		AND RM.RegisterStudentID = REGS.RegisterStudentID
	LEFT JOIN ProSolution.dbo.MarkType AS MT 
		ON MT.MarkTypeID = RM.MarkTypeID
	LEFT JOIN ProSolution.dbo.MarkTypeStatus MTS
		ON MTS.MarkTypeStatusID = MT.MarkTypeStatusID
	LEFT JOIN ProSolution.dbo.Learning_Aim AIM
		ON AIM.LEARNING_AIM_REF = CRS.QualID
	--LEFT JOIN (
	--	SELECT DISTINCT
	--		DefaultNeutralMark = ST.Setting
	--	FROM SystemSetting ST
	--	WHERE
	--		ST.Code IN ( 
	--			'TransferredMark',
	--			'WithdrawnMark',
	--			'TempWithdrawnMark',
	--			'BackFillMark',
	--			'BackFillMarkAfterStart'
	--		)
	--		AND ST.Setting IS NOT NULL
	--) DEF
	--	ON DEF.DefaultNeutralMark = MT.Mark
	WHERE
		SD.AcademicYearID = @AcademicYear
	--ORDER BY
	--	SD.AcademicYearID,
	--	CRS.Code


	--Attend Summary
	DROP TABLE IF EXISTS #AttendSummary
	SELECT
		ATT.AcademicYearID,
		ATT.SchoolCode,
		ATT.SchoolName,
		ATT.Colour,
		AttendPer = 
			CAST (
				ROUND ( 
					CASE
						WHEN SUM ( ATT.Possible ) = 0 THEN 0
						ELSE
							CAST ( SUM ( ATT.Present ) AS FLOAT )
							/
							CAST ( SUM ( ATT.Possible ) AS FLOAT )
					END
				, 3 )
			AS DECIMAL(19,4) ),
		PunctPer = 
			CAST (
				ROUND ( 
					CASE
						WHEN SUM ( ATT.Late ) = 0 THEN 1
						ELSE
							1 - (
								CAST ( SUM ( ATT.Late ) AS FLOAT )
								/
								CAST ( SUM ( ATT.Present ) AS FLOAT )
							)
					END
				, 3 )
			AS DECIMAL(19,4) )
		INTO #AttendSummary
	FROM #AttendData ATT
	GROUP BY
		ATT.AcademicYearID,
		ATT.SchoolCode,
		ATT.SchoolName,
		ATT.Colour


	--Main Query
	SELECT
		ATT.AcademicYearID,
		ATT.SchoolCode,
		SchoolName = dbo.InitCap ( ATT.SchoolName ),
		ATT.Colour,
		ATT.AttendPer,
		ATT.PunctPer
	FROM #AttendSummary ATT
	ORDER BY
		ATT.SchoolName
END