import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AppointmentResponse as AppointmentResponseModel,
  AvailabilityResponse as AvailabilityResponseModel,
  AvailabilitySlotResponse as AvailabilitySlotModel,
  GuestBookingVerificationResponse as GuestBookingVerificationResponseModel,
  PublicBookingOptionResponse as PublicBookingOptionModel,
  RequestGuestBookingVerificationRequest,
} from '../api/models';
import { PublicBookingService } from '../api/services/public-booking.service';

export type AppointmentResponse = AppointmentResponseModel;
export type AvailabilityResponse = AvailabilityResponseModel;
export type AvailabilitySlot = AvailabilitySlotModel;
export type GuestBookingVerificationResponse = GuestBookingVerificationResponseModel;
export type PublicBookingOption = PublicBookingOptionModel;

@Injectable({ providedIn: 'root' })
export class PublicBookingApiService {
  private readonly client = inject(PublicBookingService);

  getOptions(publicSlug: string): Observable<PublicBookingOption[]> {
    return this.client.publicBookingGetOptions({ publicSlug });
  }

  getAvailability(
    publicSlug: string,
    staffUserId: number | string,
    locationId: number | string,
    serviceId: number | string,
    date: string,
  ): Observable<AvailabilityResponse> {
    return this.client.publicBookingGetAvailability({
      publicSlug,
      staffUserId,
      locationId,
      serviceId,
      date,
    });
  }

  requestVerification(
    publicSlug: string,
    request: RequestGuestBookingVerificationRequest,
  ): Observable<GuestBookingVerificationResponse> {
    return this.client.publicBookingRequestVerification({
      publicSlug,
      body: request,
    });
  }

  confirmVerification(
    publicSlug: string,
    verificationId: string,
    code: string,
  ): Observable<AppointmentResponse> {
    return this.client.publicBookingConfirmVerification({
      publicSlug,
      verificationId,
      body: { code },
    });
  }
}
