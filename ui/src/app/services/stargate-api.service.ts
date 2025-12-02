import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { 
  GetPeopleResponse, 
  GetPersonResponse, 
  GetAstronautDutiesResponse 
} from '../models/person.model';

@Injectable({
  providedIn: 'root'
})
export class StargateApiService {
  private readonly baseUrl = 'http://localhost:5000';

  constructor(private http: HttpClient) { }

  getPeople(): Observable<GetPeopleResponse> {
    return this.http.get<GetPeopleResponse>(`${this.baseUrl}/Person`);
  }

  getPersonByName(name: string): Observable<GetPersonResponse> {
    return this.http.get<GetPersonResponse>(`${this.baseUrl}/Person/${encodeURIComponent(name)}`);
  }

  getAstronautDutiesByName(name: string): Observable<GetAstronautDutiesResponse> {
    return this.http.get<GetAstronautDutiesResponse>(`${this.baseUrl}/AstronautDuty/${encodeURIComponent(name)}`);
  }
}
