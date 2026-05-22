import React from "react";
import { Link } from "react-router-dom";
import Navbar from "../../components/user/Home/NavBar";
import RoomLookupFooterSection from "../../components/user/LookupTheRoom/RoomLookupFooterSection";
import { APP_ROUTES } from "../../../../utils/appRoutes";
import "./StaticInformationPage.css";

const StaticInformationPage = ({ eyebrow, title, description, sections = [] }) => {
  return (
    <>
      <Navbar />
      <main className="static-info-page">
        <div className="static-info-page__container">
          <section className="static-info-page__hero">
            {eyebrow ? <div className="static-info-page__eyebrow">{eyebrow}</div> : null}
            <h1 className="static-info-page__title">{title}</h1>
            <p className="static-info-page__description">{description}</p>

            <div className="static-info-page__actions">
              <Link className="static-info-page__action static-info-page__action--primary" to={APP_ROUTES.support}>
                Đi đến cổng hỗ trợ
              </Link>
              <Link className="static-info-page__action static-info-page__action--secondary" to={APP_ROUTES.home}>
                Về trang chủ
              </Link>
            </div>
          </section>

          <section className="static-info-page__content">
            {sections.map((section) => (
              <article className="static-info-page__card" key={section.heading}>
                <h2>{section.heading}</h2>
                {section.paragraphs.map((paragraph) => (
                  <p key={paragraph}>{paragraph}</p>
                ))}
              </article>
            ))}
          </section>
        </div>
      </main>
      <RoomLookupFooterSection />
    </>
  );
};

export default StaticInformationPage;
