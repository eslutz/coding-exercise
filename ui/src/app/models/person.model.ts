export interface Person {
  personId: number;
  name: string;
  currentRank?: string;
  currentDutyTitle?: string;
  careerStartDate?: string;
  careerEndDate?: string;
}

export interface AstronautDuty {
  id: number;
  personId: number;
  rank: string;
  dutyTitle: string;
  dutyStartDate: string;
  dutyEndDate?: string;
}

export interface BaseResponse {
  success: boolean;
  message: string;
  responseCode: number;
}

export interface GetPeopleResponse extends BaseResponse {
  people: Person[];
}

export interface GetPersonResponse extends BaseResponse {
  person: Person;
}

export interface GetAstronautDutiesResponse extends BaseResponse {
  astronautDuties: AstronautDuty[];
}
