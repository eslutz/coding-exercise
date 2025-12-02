import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { StargateApiService } from '../../services/stargate-api.service';
import { Person, AstronautDuty } from '../../models/person.model';

@Component({
  selector: 'app-astronaut-duties',
  standalone: true,
  imports: [],
  templateUrl: './astronaut-duties.component.html',
  styleUrls: ['./astronaut-duties.component.scss']
})
export class AstronautDutiesComponent implements OnInit {
  people: Person[] = [];
  selectedPerson: Person | null = null;
  astronautDuties: AstronautDuty[] = [];
  loading = false;
  loadingPeople = false;
  error: string | null = null;
  displayedColumns: string[] = ['rank', 'dutyTitle', 'dutyStartDate', 'dutyEndDate', 'status'];

  constructor(
    private apiService: StargateApiService,
    private cdr: ChangeDetectorRef
  ) { }

  ngOnInit(): void {
    this.loadPeople();
  }

  loadPeople(): void {
    console.log('loadPeople called');
    this.loadingPeople = true;
    this.error = null;
    
    console.log('Making API request to:', `${this.apiService['baseUrl']}/Person`);
    
    this.apiService.getPeople().subscribe({
      next: (response) => {
        console.log('API Response received:', response);
        if (response.success) {
          this.people = response.people || [];
          console.log('People loaded:', this.people.length);
        } else {
          this.error = response.message || 'Failed to load people';
          console.error('API returned error:', this.error);
        }
        this.loadingPeople = false;
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('Error loading people - full error:', err);
        this.error = 'Error connecting to the API. Please ensure the API is running.';
        this.loadingPeople = false;
        this.cdr.detectChanges();
      }
    });
  }

  onPersonSelect(person: Person): void {
    this.selectedPerson = person;
    this.loadAstronautDuties(person.name);
  }

  loadAstronautDuties(name: string): void {
    this.loading = true;
    this.error = null;
    this.astronautDuties = [];
    
    this.apiService.getAstronautDutiesByName(name).subscribe({
      next: (response) => {
        if (response.success) {
          this.astronautDuties = response.astronautDuties || [];
          if (this.astronautDuties.length === 0) {
            this.error = `No astronaut duties found for ${name}`;
          }
        } else {
          this.error = response.message || 'Failed to load astronaut duties';
        }
        this.loading = false;
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.error = 'Error loading astronaut duties. Please try again.';
        this.loading = false;
        this.cdr.detectChanges();
        console.error('Error loading astronaut duties:', err);
      }
    });
  }

  isCurrentDuty(duty: AstronautDuty): boolean {
    return !duty.dutyEndDate;
  }

  isRetired(duty: AstronautDuty): boolean {
    return duty.dutyTitle === 'RETIRED';
  }

  formatDate(date: string | undefined): string {
    if (!date) return 'Present';
    return new Date(date).toLocaleDateString();
  }

  getDutyStatus(duty: AstronautDuty): string {
    if (this.isRetired(duty)) return 'Retired';
    if (this.isCurrentDuty(duty)) return 'Active';
    return 'Completed';
  }

  getDutyStatusClass(duty: AstronautDuty): string {
    if (this.isRetired(duty)) return 'status-retired';
    if (this.isCurrentDuty(duty)) return 'status-active';
    return 'status-completed';
  }

  getActiveDutiesCount(): number {
    return this.astronautDuties.filter(d => this.isCurrentDuty(d) && !this.isRetired(d)).length;
  }

  hasRetiredDuty(): boolean {
    return this.astronautDuties.some(d => this.isRetired(d));
  }
}
