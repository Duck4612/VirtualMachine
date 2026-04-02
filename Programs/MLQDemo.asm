	SWI 51		;1st SWI 51, queue level starts at 0
	MVI R1 10
	MVI R2 1

CPULOOP
	SUB R1 R1 R2
	CMP R1 R2
	BNE CPULOOP
	
	SWI 51
	SWI 51
	SWI 51		;4th SWI 51, queue level goes to 1
	SWI 51
	SWI 51
	SWI 51
	SWI 51
	SWI 51		;9th SWI 51, queue level goes to 0
	SWI 51
	SWI 51
	SWI 51		;12th SWI 51, queue level still 0

	MVI R1 75
	MVI R2 1

CPULOOP2
	SUB R1 R1 R2
	CMP R1 R2
	BNE CPULOOP2

	SWI 51		;13-15th SWI 51, by now queue level is 2
	SWI 51
	SWI 51

	SWI 0