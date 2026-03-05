


MVI R3 6300	;load R3 with the desired number of CPU instructions (minus flat instruction count)
MVI R4 9	;load R4 with % for cpu instruction
MVI R5 1	;load R5 with R4 + % for io instruction

LOOP SWI 51 	;Randomly generates a number in the range of 1-(R4+R5), and simulates a cpu instruction if num <= R4, or a I/O instruction if R4 < num <= R4 + R5
			;CPU instruction substracts 1 from R3
			;I/O prints the tickcount and R3
				;increments R2 by 1
		;BNE LOOP

SWI 0