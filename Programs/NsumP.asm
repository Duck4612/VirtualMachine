;produces the sum from 1 to i, for i=1 to i=n

EMPT .STRING Empty	;sephamore/mutex keys
FULL .STRING Full
MUT1 .STRING Mutex1
MUT2 .STRING Mutex2
MUT3 .STRING Mutex3
MUT4 .STRING Mutex4
MUT5 .STRING Mutex5
MUT6 .STRING Mutex6

SHM1 .STRING Shm1	;shared memory keys
SHM2 .STRING Shm2
SHM3 .STRING Shm3
SHM4 .STRING Shm4
SHM5 .STRING Shm5
SHM6 .STRING Shm6


VA1 .WORD		;store the addresses of shared memory locations
VA2 .WORD
VA3 .WORD
VA4 .WORD
VA5 .WORD
VA6 .WORD

I .WORD 1		;storage to compensate for low register count
N .WORD 31		;produce while i < N
Link .WORD 
LastProduced .WORD



ADR R0 MUT1
SWI 13 
SWI 14
ADR R0 MUT2
SWI 13 
ADR R0 MUT3
SWI 13 
ADR R0 MUT4
SWI 13 
ADR R0 MUT5
SWI 13 
ADR R0 MUT6
SWI 13 

ADR R0 EMPT		;initialize "empty" semaphore with 6 initial count (total mutex buffers)
MVI R1 6
SWI 10 
ADR R0 FULL		;initialize "full" semaphore with 0 initial count
MVI R1 0
SWI 10 

MVI R1 4		;each shared memory will have size of 4 bytes

ADR R2 VA1		;for each shared memory region to allocate, put the virtual address of SHM[n] in VA[n]
ADR R0 SHM1
SWI 16
STR R0 R2

ADR R2 VA2
ADR R0 SHM2
SWI 16
STR R0 R2

ADR R2 VA3
ADR R0 SHM3
SWI 16
STR R0 R2

ADR R2 VA4
ADR R0 SHM4
SWI 16
STR R0 R2

ADR R2 VA5
ADR R0 SHM5
SWI 16
STR R0 R2

ADR R2 VA6
ADR R0 SHM6
SWI 16
STR R0 R2

ADR R0 MUT1
SWI 15

MVI R1 1		;R1 functions as increment holder

MutexLoop
   ;produce 1
	BL ProduceLoop	;produce
	ADR R0 EMPT	;wait empty
	SWI 11
	ADR R0 MUT1	;wait Mutex1
	SWI 14

	ADR R0 LastProduced
	LDR R2 R0
	ADR R0 VA1
	LDR R0 R0
	STR R2 R0

	ADR R0 MUT1 	;unlock mutexn
	SWI 15
	ADR R0 FULL 	;signal full
	SWI 12
	
   ;produce 2
	BL ProduceLoop	;produce
	ADR R0 EMPT	;wait empty
	SWI 11
	ADR R0 MUT2	;wait Mutex1
	SWI 14

	ADR R0 LastProduced
	LDR R2 R0
	ADR R0 VA2
	LDR R0 R0
	STR R2 R0

	ADR R0 MUT2 	;unlock mutexn
	SWI 15
	ADR R0 FULL 	;signal full
	SWI 12

   ;produce 3
	BL ProduceLoop	;produce
	ADR R0 EMPT	;wait empty
	SWI 11
	ADR R0 MUT3	;wait Mutex1
	SWI 14

	ADR R0 LastProduced
	LDR R2 R0
	ADR R0 VA3
	LDR R0 R0
	STR R2 R0

	ADR R0 MUT3 	;unlock mutexn
	SWI 15
	ADR R0 FULL 	;signal full
	SWI 12
	
   ;produce 4
	BL ProduceLoop	;produce
	ADR R0 EMPT	;wait empty
	SWI 11
	ADR R0 MUT4	;wait Mutex1
	SWI 14

	ADR R0 LastProduced
	LDR R2 R0
	ADR R0 VA4
	LDR R0 R0
	STR R2 R0

	ADR R0 MUT4 	;unlock mutexn
	SWI 15
	ADR R0 FULL 	;signal full
	SWI 12

   ;produce 5
	BL ProduceLoop	;produce
	ADR R0 EMPT	;wait empty
	SWI 11
	ADR R0 MUT5	;wait Mutex1
	SWI 14

	ADR R0 LastProduced
	LDR R2 R0
	ADR R0 VA5
	LDR R0 R0
	STR R2 R0

	ADR R0 MUT5 	;unlock mutexn
	SWI 15
	ADR R0 FULL 	;signal full
	SWI 12
	
   ;produce 6
	BL ProduceLoop	;produce
	ADR R0 EMPT	;wait empty
	SWI 11
	ADR R0 MUT6	;wait Mutex1
	SWI 14

	ADR R0 LastProduced
	LDR R2 R0
	ADR R0 VA6
	LDR R0 R0
	STR R2 R0

	ADR R0 MUT6 	;unlock mutexn
	SWI 15
	ADR R0 FULL 	;signal full
	SWI 12
   
   ;while true
	B MutexLoop	

ProduceLoop
;R1 = 1 (incrementing)
;R2 = produced value
;R3 = current value in summing from 1 to i (and otherwise is used for label addressing)
;R4 = i
;R5 = n

	ADR R3 Link
	STR R5 R3
	ADR R3 I
	LDR R4 R3
	ADR R3 N
	LDR R5 R3

	MVI R2 0
	MVI R3 1	;initializes R3 in order to sum from 1 to i

	ProduceInnerLoop
		ADD R2 R2 R3	
		CMP R4 R3
		ADD R3 R3 R1
		BNE ProduceInnerLoop

	

	ADR R3 LastProduced
	STR R2 R3
	CMP R4 R5
	BNE MutexLink

	;clean up shared memory

	SWI 0

MutexLink
	ADD R4 R4 R1
	ADR R3 I
	STR R4 R3
	ADR R3 Link
	LDR R5 R3
	BX R5


	
